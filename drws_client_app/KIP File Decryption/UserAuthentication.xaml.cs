using System;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using KIPFileDecryption.Interface;
using KIPFileDecryption.View;
using Library;
using Library.Models;
using log4net;

namespace KIPFileDecryption
{
    /// <summary>
    /// Interaction logic for UserAuthentication.xaml
    /// </summary>
    public partial class UserAuthentication : Window, ILoginPage
    {
        private static readonly ILog Log =
            LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        private static void AsyncLoggerError(string state, [CallerMemberName] string name = "")
        {
            Log.Error(name + state);
        }

        public UserAuthentication()
        {
            InitializeComponent();
            txtUsername.Focus();
        }

        #region Events

        private void UserAuthentication_OnClosing(object sender, CancelEventArgs e)
        {
            Application.Current.Properties.Clear();
            Application.Current.Shutdown();
        }

        private async void UserAuthentication_OnLoaded(object sender, RoutedEventArgs e)
        {
            Hide();
            var progressBar = new IndeterminateProgressBar("Loading application and cleaning folders", this);
            progressBar.Show();

            try
            {
                var tokenResult = await ApiHelper.GetTokenAsync();

                //reconnection for network issue
                if (!tokenResult.Item2)
                {
                    progressBar.Close();
                    var reconnectionMessageBox = new LoginPageReconnection(this,true,true, "", "");
                    reconnectionMessageBox.Show();
                    return;
                }
                else
                {
                    SessionData.Token = tokenResult.Item1;
                    SessionData.TokenTimerStart();
                }
                SessionData.Network = EnumHelper.GetNetwork(ConfigurationManager.AppSettings["networkid"]);
            }
            catch (Exception exception)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                //reconnection for network issue
                progressBar.Close();
                var reconnectionMessageBox = new LoginPageReconnection(this, true, true, "", "");
                reconnectionMessageBox.Show();
                return;
            }

            //check using sso login
            try
            {
                bool usingSsoLogin;
                try
                {
                    
                    usingSsoLogin = ConfigHelper.GetBool("Access");
                }
                catch (Exception exception)
                {
                    progressBar.Close();
                    AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                    LoginPageMessageBox.Show(this, "", "The application cannot be launched as the settings are corrupted. Please contact SMC support.", MessageBoxButton.OK);
                    Application.Current.Properties.Clear();
                    Application.Current.Shutdown();
                    return;
                }
                if (usingSsoLogin)
                {
                    var getCurrentUserName = await SsoHelper.GetCurrentUserName();
                    if (!getCurrentUserName.Item1)
                    {
                        progressBar.Close();
                        var reconnectionMessageBox = new LoginPageReconnection(this, true, true, "", "");
                        reconnectionMessageBox.Show();
                        return;
                    }

                    var userName = getCurrentUserName.Item2;
                    var getUserReturn = await ApiHelper.GetUserSso(userName);

                    var getUserResult = getUserReturn.Item1;
                    var user = getUserReturn.Item2;
                    var errorMsg = getUserReturn.Item3;

                    if (getUserResult)
                    {
                        SessionData.SessionTimerStart();
                        SessionData.User = user;
                        
                        var getAppSettingData = await ApiHelper.GetAppSettingData();
                        if (getAppSettingData.Item2)
                        {
                            //clean local folder
                            await AsyncCleanLocalFolder();
                            SessionData.AppSettingData = getAppSettingData.Item1;
                            MainWindow = new MainWindow(this);
                            SessionData.MainWindow = MainWindow;
                            MainWindow.Show();
                        }

                        else
                        {
                            //reconnection for session invalid
                            progressBar.Close();
                            var reconnectionMessageBox = new LoginPageReconnection(this, false, true, "", "");
                            reconnectionMessageBox.Show();
                            return;
                        }
                        
                    }
                    else
                    {
                        LoginPageMessageBox.Show(this, "", errorMsg, MessageBoxButton.OK);
                        Close();
                        Application.Current.Properties.Clear();
                        Application.Current.Shutdown();
                        return;
                    }
                }
                else
                {
                    Show();
                }
                progressBar.Close();
            }
            catch (Exception exception)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                progressBar.Close();
                var reconnectionMessageBox = new LoginPageReconnection(this, true, true, "", "");
                reconnectionMessageBox.Show();
            }
        }

        #endregion Events

        #region Properties

        public MainWindow MainWindow { get; set; }

        #endregion Properties

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            await Login();
        }

        protected override async void OnKeyDown(KeyEventArgs e)
        {
            if (Keyboard.IsKeyDown(Key.Enter))
            {
                await Login();
            }
        }

        private async Task Login()
        {
            bool usingSso;
            User user;
            bool getUserResult;
            string errorMsg;

            Hide();
            var progressBar = new IndeterminateProgressBar("Loading application and cleaning folders", this);
            progressBar.Show();

            //if empty username, will try to connect using SSO
            var userName = txtUsername.Text.Trim();
            var nric = txtPassword.Password.Trim();
            if (string.IsNullOrEmpty(nric))
            {
                nric = "";
            }

            usingSso = string.IsNullOrWhiteSpace(txtUsername.Text);

            if (usingSso)
            {
                try
                {
                    var getCurrentUserName = await SsoHelper.GetCurrentUserName();
                    if (!getCurrentUserName.Item1)
                    {
                        progressBar.Close();
                        var reconnectionMessageBox = new LoginPageReconnection(this, true, false, userName, nric);
                        reconnectionMessageBox.Show();
                        return;
                    }

                    var currentUserName = getCurrentUserName.Item2;
                    var getUserReturn = await ApiHelper.GetUserSso(currentUserName);
                    getUserResult = getUserReturn.Item1;
                    user = getUserReturn.Item2;
                    errorMsg = getUserReturn.Item3;
                }
                catch (Exception e)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                    progressBar.Close();
                    var reconnectionMessageBox = new LoginPageReconnection(this, true, false, userName, nric);
                    reconnectionMessageBox.Show();
                    return;
                }
            }
            else
            {
                try
                {
                    var loginUat = new LoginUat
                    {
                        Username = userName,
                        Nric = nric,
                        Network = SessionData.Network
                    };
                    var getUserReturn = await ApiHelper.GetUserUat(loginUat);
                    getUserResult = getUserReturn.Item1;
                    user = getUserReturn.Item2;
                    errorMsg = getUserReturn.Item3;
                }
                catch (Exception e)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                    progressBar.Close();
                    var reconnectionMessageBox = new LoginPageReconnection(this, true, false, userName, nric);
                    reconnectionMessageBox.Show();
                    return;
                }
            }

            if (getUserResult)
            {
                try
                {
                    SessionData.SessionTimerStart();
                    SessionData.User = user;

                    var getAppSettingData = await ApiHelper.GetAppSettingData();
                    if (getAppSettingData.Item2)
                    {
                        //clean local folder
                        await AsyncCleanLocalFolder();

                        SessionData.AppSettingData = getAppSettingData.Item1;
                        MainWindow = new MainWindow(this);
                        SessionData.MainWindow = MainWindow;
                        MainWindow.Show();
                        progressBar.Close();
                        return;
                    }
                    else
                    {
                        //reconnection for session invalid
                        progressBar.Close();
                        var reconnectionMessageBox = new LoginPageReconnection(this, false, false, userName, nric);
                        reconnectionMessageBox.Show();
                        return;
                    }
                    
                }
                catch (Exception e)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                    progressBar.Close();
                    var reconnectionMessageBox = new LoginPageReconnection(this, true, false, userName, nric);
                    reconnectionMessageBox.Show();
                    return;
                }
            }
            else
            {
                LoginPageMessageBox.Show(this, "", errorMsg, MessageBoxButton.OK);
                progressBar.Close();
                Show();
            }
        }

        public void ShowLoginPage()
        {
            Show();
            txtUsername.Clear();
            txtPassword.Clear();
            txtUsername.Focus();
        }

        private async Task AsyncCleanLocalFolder()
        {
            try
            {
                await LocalFileHelper.CleanLocalFolder();
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
            }
        }
    }
}
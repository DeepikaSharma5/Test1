using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using Library;
using Library.Models;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for LoginPageReconnection.xaml
    /// </summary>
    public partial class LoginPageReconnection : Window
    {
        public static readonly int ERROR_DB_FAILURE = 1000;
        public static readonly int ERROR_AD_FAILURE = 1001;

        private static void AsyncLoggerError(string state, [CallerMemberName] string name = "")
        {
            Log.Error(name + state);
        }

        // Usage - LoginPageReconnection(......., ERROR_DB_FAILURE);
        public LoginPageReconnection(UserAuthentication loginPage, bool isNetworkIssue, bool isFromOnLoaded, string userName, string nric)
        {
            InitializeComponent();
            DataContext = this;
            Owner = loginPage;
            _loginPage = loginPage;
            Message = isNetworkIssue
                ? "Error connecting to server. Reconnection will be attempted." + SessionData.NetWorkErrorMsg
                : "Your session has ended due to inactivity and changes (if any) have not been saved. The session will be restarted.";
            _isFromOnLoaded = isFromOnLoaded;
            _userName = userName;
            _nric = nric;
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private readonly UserAuthentication _loginPage;
        private readonly bool _isFromOnLoaded;
        private readonly string _userName;
        private readonly string _nric;

        #endregion Properties

        #region BindingProperties

        public string Caption { get; set; }

        public string Message { get; set; }

        #endregion BindingProperties

        #region Events

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            await AsyncReconnect();
        }

        #endregion Events

        #region AsyncMethods

        private async Task AsyncReconnect()
        {
            Hide();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _loginPage);
            progressBar.Show();

            if (_isFromOnLoaded)
            {
                var success = false;
                var tryingCount = 0;
                while (tryingCount < 3 && !success)
                {
                    try
                    {
                        var tokenResult = await ApiHelper.GetTokenAsync();

                        if (tokenResult.Item2)
                        {
                            SessionData.Token = tokenResult.Item1;
                            SessionData.TokenTimerStart();
                            SessionData.Network = EnumHelper.GetNetwork(ConfigurationManager.AppSettings["networkid"]);
                            
                            //start checking sso
                            bool usingSsoLogin;
                            try
                            {
                                usingSsoLogin = ConfigHelper.GetBool("Access");
                            }
                            catch (Exception e)
                            {
                                progressBar.Close();
                                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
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
                                    success = false;
                                    tryingCount++;
                                }
                                else
                                {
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
                                            success = true;
                                            SessionData.AppSettingData = getAppSettingData.Item1;
                                            _loginPage.MainWindow = new MainWindow(_loginPage);
                                            SessionData.MainWindow = _loginPage.MainWindow;
                                            _loginPage.MainWindow.Show();
                                            progressBar.Close();
                                            Close();
                                            return;
                                        }
                                        else
                                        {
                                            success = false;
                                            tryingCount++;
                                        }

                                    }
                                    else
                                    {
                                        progressBar.Close();
                                        LoginPageMessageBox.Show(_loginPage, "", errorMsg, MessageBoxButton.OK);
                                        Application.Current.Properties.Clear();
                                        Application.Current.Shutdown();
                                        return;
                                    }
                                }
                            }
                            else
                            {
                                success = true;
                            }
                        }
                        else
                        {
                            success = false;
                            tryingCount++;
                        }

                    }
                    catch (Exception exception)
                    {
                        success = false;
                        tryingCount++;
                        AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                    }
                }

                if (!success)
                {
                    progressBar.Close();
                    LoginPageMessageBox.Show(_loginPage, "", SessionData.NetWorkErrorMsg, MessageBoxButton.OK);
                    Application.Current.Properties.Clear();
                    Application.Current.Shutdown();
                }
                else
                {
                    progressBar.Close();
                    _loginPage.Show();
                    Close();
                }
            }
            else
            {
                var success = false;
                var tryingCount = 0;
                while (tryingCount < 3 && !success)
                {
                    try
                    {
                        bool usingSso;
                        User user;
                        var getUserResult = false;
                        string errorMsg;

                        //if empty username, will try to connect using SSO
                        usingSso = string.IsNullOrWhiteSpace(_userName);

                        if (usingSso)
                        {
                            var getCurrentUserName = await SsoHelper.GetCurrentUserName();
                            if (!getCurrentUserName.Item1)
                            {
                                success = false;
                                tryingCount++;
                                continue;
                            }
                            else
                            {
                                var currentUserName = getCurrentUserName.Item2;
                                var getUserReturn = await ApiHelper.GetUserSso(currentUserName);
                                getUserResult = getUserReturn.Item1;
                                user = getUserReturn.Item2;
                                errorMsg = getUserReturn.Item3;
                            }
                        }
                        else
                        {
                            var loginUat = new LoginUat
                            {
                                Username = _userName,
                                Nric = _nric,
                                Network = SessionData.Network
                            };
                            var getUserReturn = await ApiHelper.GetUserUat(loginUat);
                            getUserResult = getUserReturn.Item1;
                            user = getUserReturn.Item2;
                            errorMsg = getUserReturn.Item3;
                        }

                        if (getUserResult)
                        {
                            SessionData.SessionTimerStart();
                            SessionData.User = user;

                            var getAppSettingData = await ApiHelper.GetAppSettingData();
                            if (getAppSettingData.Item2)
                            {
                                success = true;
                                SessionData.AppSettingData = getAppSettingData.Item1;

                                progressBar.Close();
                                _loginPage.MainWindow = new MainWindow(_loginPage);
                                SessionData.MainWindow = _loginPage.MainWindow;
                                _loginPage.MainWindow.Show();
                                Close();
                                return;
                            }
                            else
                            {
                                success = false;
                                tryingCount++;
                            }
                        }
                        else
                        {
                            LoginPageMessageBox.Show(this, "", errorMsg, MessageBoxButton.OK);
                            return;
                        }
                    }
                    catch (Exception e)
                    {
                        success = false;
                        tryingCount++;
                        AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                    }
                }

                if (!success)
                {
                    progressBar.Close();
                    LoginPageMessageBox.Show(_loginPage, "", SessionData.NetWorkErrorMsg, MessageBoxButton.OK);
                    Application.Current.Properties.Clear();
                    Application.Current.Shutdown();
                }
                else
                {
                    progressBar.Close();
                    _loginPage.MainWindow = new MainWindow(_loginPage);
                    SessionData.MainWindow = _loginPage.MainWindow;
                    _loginPage.MainWindow.Show();
                    Close();
                }
            }
        }

        #endregion
    }
}

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using Library;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for ReconnectionMessageBox.xaml
    /// </summary>
    public partial class ReconnectionMessageBox : Window
    {
        public ReconnectionMessageBox(MainWindow mainWindow, bool isNetworkIssue, string errorCode)
        {
            InitializeComponent();
            DataContext = this;
            Owner = mainWindow;
            _mainWindow = mainWindow;
            Message = isNetworkIssue
                ? string.Format("Error connecting to server. Reconnection will be attempted. ({0})", errorCode)
                : string.Format("Your session has ended due to inactivity and changes (if any) have not been saved. The session will be restarted. ({0})", errorCode);
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static void AsyncLoggerError(string state, [CallerMemberName] string name = "")
        {
            Log.Error(name + state);
        }
        private static void AsyncLoggerDebug(string state, [CallerMemberName] string name = "")
        {
            Log.Debug(name + state);
        }

        private MainWindow _mainWindow;

        #endregion Properties

        #region BindingProperties

        public string Caption { get; set; }

        public string Message { get; set; }

        #endregion BindingProperties

        #region PublicMethods

        #endregion PublicMethods

        #region Events

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            await AsyncReconnect();
        }

        #endregion Events

        #region AsyncMethods

        private async Task AsyncReconnect()
        {
            Hide();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _mainWindow);
            progressBar.Show();

            //try 3 times reconnection
            var success = false;
            var tryingCount = 0;
            while (tryingCount < 3 && !success)
            {
                try
                {
                    var dbCheck = await ApiHelper.CheckDBStatus();
                    if (dbCheck)
                    {
                        var tokenResult = await ApiHelper.GetTokenAsync();

                        if (tokenResult.Item2)
                        {
                            SessionData.Token = tokenResult.Item1;
                            SessionData.TokenTimerStart();
                            SessionData.Network = EnumHelper.GetNetwork(ConfigurationManager.AppSettings["networkid"]);
                            AsyncLoggerDebug(string.Format(" - SessionKey: {0}", "SessionKey"));

                            var updateSessionKey = await ApiHelper.UpdateSessionKey();
                            if (updateSessionKey)
                            {
                                success = true;
                            }
                            else
                            {
                                tryingCount++;
                            }
                        }
                        else
                        {
                            tryingCount++;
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
                Close();
                DrwsMessageBox.Show(_mainWindow, "", SessionData.NetWorkErrorMsg + SessionData.NetworkError, MessageBoxButton.OK);
                _mainWindow.CancelBlurBackground();
                Application.Current.Properties.Clear();
                Application.Current.Shutdown();
            }
            else
            {
                progressBar.Close();
                Close();
                DrwsMessageBox.Show(_mainWindow, "", "Reconnection is successful", MessageBoxButton.OK);
                _mainWindow.CancelBlurBackground();
                _mainWindow.RedirectToMainPage();
            }
        }

        #endregion
    }
}

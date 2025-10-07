using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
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
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for LoginPageMessageBox.xaml
    /// </summary>
    public partial class LoginPageMessageBox : Window
    {
        public LoginPageMessageBox()
        {
            InitializeComponent();
            DataContext = this;
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static LoginPageMessageBox _messageBox;
        private static MessageBoxResult _result = MessageBoxResult.No;

        #endregion Properties

        #region PublicMethods

        public static MessageBoxResult Show(Window owner, string caption, string msg, MessageBoxButton button)
        {
            _messageBox = new LoginPageMessageBox
            { Caption = caption, Message = msg, Owner = owner };
            SetVisibilityOfButtons(button);
            _messageBox.ShowDialog();

            return _result;
        }

        #endregion PublicMethods

        #region BindingProperties

        public string Caption { get; set; }

        public string Message { get; set; }

        #endregion BindingProperties

        #region PrivateMethods

        private static void SetVisibilityOfButtons(MessageBoxButton button)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");

            switch (button)
            {
                case MessageBoxButton.OK:
                    _messageBox.ButtonNo.Visibility = Visibility.Collapsed;
                    _messageBox.ButtonYes.Visibility = Visibility.Collapsed;
                    _messageBox.ButtonOk.Visibility = Visibility.Visible;
                    _messageBox.ButtonOk.Focus();
                    break;

                case MessageBoxButton.YesNo:
                    _messageBox.ButtonNo.Visibility = Visibility.Visible;
                    _messageBox.ButtonYes.Visibility = Visibility.Visible;
                    _messageBox.ButtonOk.Visibility = Visibility.Collapsed;
                    _messageBox.ButtonNo.Focus();
                    break;
            }
            Log.Debug(methodName + "-");
        }

        #endregion PrivateMethods

        #region Events

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");

            SessionData.ResetSessionTimer();

            if (Equals(sender, ButtonOk))
                _result = MessageBoxResult.OK;
            else if (Equals(sender, ButtonYes))
                _result = MessageBoxResult.Yes;
            else if (Equals(sender, ButtonNo))
                _result = MessageBoxResult.No;
            else
                _result = MessageBoxResult.None;
            Log.Debug(methodName + "-");
            _messageBox.Close();
        }

        #endregion Events
    }
}

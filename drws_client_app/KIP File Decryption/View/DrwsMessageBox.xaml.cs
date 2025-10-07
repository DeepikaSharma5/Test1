using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using Library;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for DrwsMessageBox.xaml
    /// </summary>
    public partial class DrwsMessageBox : Window
    {
        public DrwsMessageBox()
        {
            InitializeComponent();
            DataContext = this;
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static DrwsMessageBox _messageBox;
        private static MessageBoxResult _result = MessageBoxResult.No;

        #endregion Properties

        #region PublicMethods

        public static MessageBoxResult Show(Window owner, string caption, string msg, MessageBoxButton button)
        {
            _messageBox = new DrwsMessageBox
            { Caption = caption, Message = msg, Owner = owner };
            SetVisibilityOfButtons(button);
            _messageBox.ShowDialog();

            return _result;
        }

        public static MessageBoxResult Show(string caption, string msg, MessageBoxButton button)
        {
            _messageBox = new DrwsMessageBox
                { Caption = caption, Message = msg };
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
        }

        #endregion PrivateMethods

        #region Events

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            if (Equals(sender, ButtonOk))
                _result = MessageBoxResult.OK;
            else if (Equals(sender, ButtonYes))
                _result = MessageBoxResult.Yes;
            else if (Equals(sender, ButtonNo))
                _result = MessageBoxResult.No;
            else
                _result = MessageBoxResult.None;
            _messageBox.Close();
        }

        #endregion Events
    }
}
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using KIPFileDecryption.Data;
using Library;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for UserPinInput.xaml
    /// </summary>
    public partial class UserPinInput : Window, INotifyPropertyChanged
    {
        public UserPinInput(Window main)
        {
            InitializeComponent();
            Owner = main;
            DataContext = this;
            CapsLockVisibility = Visibility.Hidden;
            Pin.Focus();
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static UserPinInput _userPinInput;
        private static MessageBoxResult _result = MessageBoxResult.No;

        public event PropertyChangedEventHandler PropertyChanged;

        public static string PinResult { get; set; }

        #endregion Properties

        #region PublicMethods

        public static Tuple<MessageBoxResult, string> ShowUserPinInput(Window main)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            _userPinInput = new UserPinInput(main);
            _userPinInput.ShowDialog();

            return new Tuple<MessageBoxResult, string>(_result, PinResult);
        }

        #endregion PublicMethods

        #region Events

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
            
            PinResult = "";
            if (Equals(sender, ButtonOk))
            {
                var detecting = true;
                while (detecting)
                {
                    var smartCardDetectedResult = PkiHelper.DetectSmartCard();
                    if (smartCardDetectedResult.Item1)
                    {
                        detecting = false;
                    }
                    else
                    {
                        var msgBoxResult = DrwsMessageBox.Show(this, "", smartCardDetectedResult.Item2, MessageBoxButton.YesNo);
                        if (msgBoxResult == MessageBoxResult.No)
                        {
                            return;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(Pin.Password))
                {
                    _result = MessageBoxResult.OK;
                    PinResult = Pin.Password;
                }
                else
                {
                    DrwsMessageBox.Show(this, "", "Pin can't be empty", MessageBoxButton.OK);
                    return;
                }
            }
            else
                _result = MessageBoxResult.Cancel;
            _userPinInput.Close();
        }

        private void Pin_OnKeyUp(object sender, KeyEventArgs e)
        {
            SessionData.ResetSessionTimer();

            //detect capslock
            if ((Keyboard.GetKeyStates(Key.CapsLock) & KeyStates.Toggled) == KeyStates.Toggled)
            {
                CapsLockVisibility = Visibility.Visible;
            }
            else
            {
                CapsLockVisibility = Visibility.Hidden;
            }

            if (e.Key == Key.Enter)
            {
                PinResult = "";
                if (!string.IsNullOrEmpty(Pin.Password))
                {
                    _result = MessageBoxResult.OK;
                    PinResult = Pin.Password;
                }
                else
                {
                    DrwsMessageBox.Show(this, "", "Pin can't be empty", MessageBoxButton.OK);
                    return;
                }
                _userPinInput.Close();
            }
        }

        private void UIElement_OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            //detect capslock
            if ((Keyboard.GetKeyStates(Key.CapsLock) & KeyStates.Toggled) == KeyStates.Toggled)
            {
                CapsLockVisibility = Visibility.Visible;
            }
            else
            {
                CapsLockVisibility = Visibility.Hidden;
            }
        }

        #endregion Events

        #region PrivateMethods

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion

        #region BindingProperties

        private Visibility _capsLockVisibility;

        public Visibility CapsLockVisibility
        {
            get { return _capsLockVisibility; }
            set
            {
                _capsLockVisibility = value;
                OnPropertyChanged("CapsLockVisibility");
            }
        }

        #endregion
    }
}
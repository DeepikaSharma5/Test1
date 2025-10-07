using System.Diagnostics;
using System.Reflection;
using System.Windows;
using KIPFileDecryption.Data;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for Declaration.xaml
    /// </summary>
    public partial class Declaration : Window
    {
        public Declaration()
        {
            InitializeComponent();
            DataContext = this;
        }

        #region Properties

        private static Declaration _declaration;
        private static MessageBoxResult _result = MessageBoxResult.No;

        #endregion Properties

        #region PublicMethods

        public static MessageBoxResult Show(Window window, string msg)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            _declaration = new Declaration { Message = msg , Owner = window};
            _declaration.ShowDialog();

            return _result;
        }

        #endregion PublicMethods

        #region BindingProperties

        public string Message { get; set; }

        #endregion BindingProperties

        #region Events

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            if (Equals(sender, ButtonYes))
                _result = MessageBoxResult.Yes;
            else if (Equals(sender, ButtonNo))
                _result = MessageBoxResult.No;
            else
                _result = MessageBoxResult.None;
            _declaration.Close();
        }

        #endregion Events
    }
}
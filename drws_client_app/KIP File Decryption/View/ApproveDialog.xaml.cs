using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using KIPFileDecryption.Data;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for ApproveDialog.xaml
    /// </summary>
    public partial class ApproveDialog : Window
    {
        public ApproveDialog(string caption, Window main)
        {
            InitializeComponent();
            DataContext = this;
            Owner = main;
            Caption = caption;
            Remark = "";
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private MessageBoxResult _result = MessageBoxResult.No;
        private string RemarkPlaceHolder => "Remark here";

        #endregion Properties

        #region EventMethods

        private void Window_ContentRendered(object sender, EventArgs e)
        {
            SessionData.ResetSessionTimer();

            RemarkTextBox.SelectAll();
            RemarkTextBox.Focus();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "+");
            SessionData.ResetSessionTimer();

            if (Equals(sender, ButtonOk))
            {
                _result = MessageBoxResult.OK;
                Close();
            }
            else if (Equals(sender, ButtonCancel))
            {
                _result = MessageBoxResult.Cancel;
                Close();
            }
            else
            {
                _result = MessageBoxResult.None;
                Close();
            }
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        private void RemarkTextBox_OnKeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                _result = MessageBoxResult.OK;
                Close();
            }
        }

        #endregion EventMethods

        #region PrivateMethod

        #endregion PrivateMethod

        #region PublicMethods

        public new Tuple<MessageBoxResult, string> Show()
        {
            ShowDialog();

            return new Tuple<MessageBoxResult, string>(_result, Remark);
        }

        #endregion PublicMethods

        #region BindingProperties

        public string Remark { get; set; }
        public string Caption { get; set; }

        #endregion BindingProperties
    }
}
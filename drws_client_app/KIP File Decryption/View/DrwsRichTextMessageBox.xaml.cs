using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using Library;
using log4net;
using System.Windows.Documents;

using System.Windows.Controls;
using System.Collections.Generic;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for DrwsRichTextMessageBox.xaml
    /// </summary>
    public partial class DrwsRichTextMessageBox : Window
    {
        public DrwsRichTextMessageBox()
        {
            InitializeComponent();
            DataContext = this;
        }

        public DrwsRichTextMessageBox(Window owner, string caption, List<TextBlock> message, MessageBoxButton button)
        {
            InitializeComponent();
            DataContext = this;
            Caption = caption;
            Message = message;
            Owner = owner;
            foreach (TextBlock textblock in message)
            {
                ErrorStack.Children.Add(textblock);
            }
        }



        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static DrwsRichTextMessageBox _messageBox;
        private static MessageBoxResult _result = MessageBoxResult.No;

        #endregion Properties

        #region PublicMethods

        public static MessageBoxResult FlashGuardWriteError(Window owner) {
            List<TextBlock> textBlocks = new List<TextBlock>();
            TextBlock textblock = new TextBlock();
            textblock.Style = Application.Current.TryFindResource("MessageBoxSecondHeader") as Style;
            Run msg1 = new Run()
            {
                Text = "Please use a "
            };
            Run msg2 = new Run()
            {
                Text = "WHITE KIP FG",
                FontWeight = FontWeights.Bold
            };
            Run msg3 = new Run()
            {
                Text = " for decrypting files."
            };
            textblock.Inlines.Add(msg1);
            textblock.Inlines.Add(msg2);
            textblock.Inlines.Add(msg3);
            textBlocks.Add(textblock);
            return Show(owner, "ERROR", textBlocks, MessageBoxButton.OK);
        }

        public static MessageBoxResult InvalidCertError(Window owner)
        {
            List<TextBlock> textBlocks = new List<TextBlock>();
            TextBlock textblock = new TextBlock();
            textblock.Style = Application.Current.TryFindResource("MessageBoxDoubleSecondHeader") as Style;
            Run msg1 = new Run()
            {
                Text = "User: ",
                FontWeight = FontWeights.Bold
            };
            Run msg2 = new Run()
            {
                Text = "Please contact your SMC for assistance. "
            };
            textblock.Inlines.Add(msg1);
            textblock.Inlines.Add(msg2);
            TextBlock textblock1 = new TextBlock();
            textblock1.Style = Application.Current.TryFindResource("MessageBoxDoubleSecondHeader") as Style;
            Run msg3 = new Run()
            {
                Text = "SMC: ",
                FontWeight = FontWeights.Bold
            };
            Run msg4 = new Run()
            {
                Text = "Please update the Requestor/Approving Officer’s cert into AD"
            };
            textblock1.Inlines.Add(msg3);
            textblock1.Inlines.Add(msg4);
            textBlocks.Add(textblock);
            textBlocks.Add(textblock1);
            return Show(owner, "ERROR", textBlocks, MessageBoxButton.OK);
        }

        #endregion PublicMethods

        #region BindingProperties

        public string Caption { get; set; }

        public string BoldLineOne { get; set; }
        public string LineOne { get; set; }
        public string BoldLineTwo { get; set; }
        public string LineTwo { get; set; }
        public List<TextBlock> Message { get; set; }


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

        private static MessageBoxResult Show(Window owner, string caption, List<TextBlock> message, MessageBoxButton button)
        {
            _messageBox = new DrwsRichTextMessageBox(owner, caption, message, button);
            SetVisibilityOfButtons(button);
            _messageBox.ShowDialog();

            return _result;
        }

        private static MessageBoxResult Show(string caption, List<TextBlock> message, MessageBoxButton button)
        {
            _messageBox = new DrwsRichTextMessageBox
            { Caption = caption, Message = message };
            SetVisibilityOfButtons(button);
            _messageBox.ShowDialog();

            return _result;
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
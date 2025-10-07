using System.Collections.Generic;
using System.Windows;
using KIPFileDecryption.Data;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for ValidationMessageBox.xaml
    /// </summary>
    public partial class ValidationMessageBox : Window
    {
        public ValidationMessageBox(List<string> missingFields, Window main)
        {
            InitializeComponent();
            DataContext = this;
            Owner = main;

            var fields = missingFields.ToArray();
            First.Text = fields[0];
            if (fields.Length >= 2)
            {
                Second.Text = fields[1];
            }
            if (fields.Length >= 3)
            {
                Third.Text = fields[2];
            }
            if (fields.Length >= 4)
            {
                Fourth.Text = fields[3];
            }
            if (fields.Length >= 5)
            {
                Fifth.Text = fields[4];
            }
        }

        #region Properties

        #endregion Properties

        #region BindingProperties

        public string Message { get; set; }

        #endregion BindingProperties

        #region Events

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            Close();
        }

        #endregion Events
    }
}
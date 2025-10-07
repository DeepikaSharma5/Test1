using System.Diagnostics;
using System.Reflection;
using System.Windows;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for IndeteminateProgressBar.xaml
    /// </summary>
    public partial class IndeterminateProgressBar : Window
    {
        public IndeterminateProgressBar(string header, Window main)
        {
            InitializeComponent();
            DataContext = this;
            Header = header;
            Owner = main;
        }

        #region PrivateProperties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);
        
        #endregion PrivateProperties

        #region BindingProperties

        public string Header { get; set; }

        #endregion BindingProperties
    }
}
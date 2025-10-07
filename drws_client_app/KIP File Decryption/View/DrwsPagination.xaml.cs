using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using KIPFileDecryption.Data;
using KIPFileDecryption.Interface;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for DrwsPagination.xaml
    /// </summary>
    public partial class DrwsPagination : Page, INotifyPropertyChanged
    {
        public DrwsPagination(IPagination paginationPage, int totalPages)
        {
            InitializeComponent();
            DataContext = this;

            _paginationPage = paginationPage;
            _totalPages = totalPages;
            _pages = GetPages(totalPages);
            _currentPage = 1;
            _pageNumberInput = CurrentPage.ToString();
        }

        #region EventMethods

        private void NextButton_OnClick(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            if (CurrentPage == TotalPages) return;
            CurrentPage++;
            PageNumberInput = CurrentPage.ToString();
            _paginationPage.SetCurrentPage(CurrentPage);
            _paginationPage.UpdateTable();
            Log.Debug(methodName + "-");
        }

        private void LastButton_OnClick(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            if (CurrentPage == TotalPages) return;
            CurrentPage = TotalPages;
            PageNumberInput = CurrentPage.ToString();
            _paginationPage.SetCurrentPage(CurrentPage);
            _paginationPage.UpdateTable();
            Log.Debug(methodName + "-");
        }

        private void PreviousButton_OnClick(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            if (CurrentPage == 1) return;
            CurrentPage--;
            PageNumberInput = CurrentPage.ToString();
            _paginationPage.SetCurrentPage(CurrentPage);
            _paginationPage.UpdateTable();
            Log.Debug(methodName + "-");
        }

        private void FirstButton_OnClick(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            if (CurrentPage == 1) return;
            CurrentPage = 1;
            PageNumberInput = CurrentPage.ToString();
            _paginationPage.SetCurrentPage(CurrentPage);
            _paginationPage.UpdateTable();
            Log.Debug(methodName + "-");
        }

        private void GoButton_OnClick(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            var pageNumberValid = ValidatePageNumber();
            if (pageNumberValid)
            {
                _paginationPage.SetCurrentPage(CurrentPage);
                _paginationPage.UpdateTable();
            }
            Log.Debug(methodName + "-");
        }

        #endregion EventMethods

        #region Properties

        public event PropertyChangedEventHandler PropertyChanged;

        private readonly IPagination _paginationPage;

        #endregion Properties

        #region PrivateMethods

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private static readonly ILog Log =

            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private int[] GetPages(int totalPages)
        {
            var list = new List<int>();
            var i = 1;
            while (i <= totalPages)
            {
                list.Add(i);
                i++;
            }

            return list.ToArray();
        }

        private bool ValidatePageNumber()
        {
            var s = PageNumberInput;
            var result = int.TryParse(s, out var number);
            if (!result)
            {
                PageNumberInput = CurrentPage.ToString();
                return false;
            }

            CurrentPage = number;
            if (CurrentPage > TotalPages)
            {
                CurrentPage = TotalPages;
            }

            if (CurrentPage < 1)
            {
                CurrentPage = 1;
            }
            PageNumberInput = CurrentPage.ToString();

            return true;
        }

        #endregion PrivateMethods

        #region BindingProperties

        private int _totalPages;

        public int TotalPages
        {
            get { return _totalPages; }
            set
            {
                _totalPages = value;
                OnPropertyChanged("TotalPages");
            }
        }

        private int _currentPage;

        public int CurrentPage
        {
            get { return _currentPage; }
            set
            {
                _currentPage = value;
                OnPropertyChanged("CurrentPage");
            }
        }

        private int[] _pages;

        public int[] Pages
        {
            get { return _pages; }
            set
            {
                _pages = value;
                OnPropertyChanged("Pages");
            }
        }

        private string _pageNumberInput;

        public string PageNumberInput
        {
            get { return _pageNumberInput; }
            set
            {
                _pageNumberInput = value;
                OnPropertyChanged("PageNumberInput");
            }
        }

        #endregion BindingProperties
    }
}
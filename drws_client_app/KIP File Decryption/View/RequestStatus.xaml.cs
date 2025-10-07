using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using KIPFileDecryption.Interface;
using KIPFileDecryption.Models;
using KIPFileDecryption.ViewModel;
using Library;
using Library.Models;
using log4net;
using Newtonsoft.Json;
using RequestModel = KIPFileDecryption.ViewModel.RequestModel;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for RequestStatus.xaml
    /// </summary>
    public partial class RequestStatus : Page, INotifyPropertyChanged, IPagination
    {
        private static void AsyncLoggerInfo(string state, [CallerMemberName] string name = "")
        {
            Log.Info(name + state);
        }
        private static void AsyncLoggerError(string state, [CallerMemberName] string name = "")
        {
            Log.Error(name + state);
        }
        private static void AsyncLoggerDebug(string state, [CallerMemberName] string name = "")
        {
            Log.Debug(name + state);
        }
        public RequestStatus(IMainWindow mainWindow, MainWindow main)
        {
            InitializeComponent();

            _mainWindow = mainWindow;
            _main = main;
            DataContext = this;
            _user = SessionData.User;
            _currentPage = 1;

            SearchText = "";
            RequestCodeSortVisibility = Visibility.Hidden;
            StatusSortVisibility = Visibility.Hidden;
            ApproverSortVisibility = Visibility.Hidden;
            DateCreatedSortVisibility = Visibility.Hidden;
            DateExpirySortVisibility = Visibility.Hidden;

            _isFirstTimeLoading = true;
            _isFirstDateChanging = true;
            SetDefaultSearchDates();
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private readonly User _user;
        private IMainWindow _mainWindow;
        private MainWindow _main;
        private ObservableCollection<RequestModel> Requests { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;

        private TextBlock _lastHeaderClicked = null;
        private ListSortDirection _lastDirection = ListSortDirection.Ascending;
        private int _currentPage;
        private bool _isFirstTimeLoading;
        private bool _isFirstDateChanging;

        #endregion Properties

        #region EventMethods

        private async void RequestStatus_OnLoaded(object sender, RoutedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
            progressBar.Show();

            var hasNetworkIssue = false;
            var sessionValid = true;
            var requests = new List<ClientRequest>();
            try
            {
                var getRequests = await ApiHelper.GetRoPendingRequests();
                AsyncLoggerDebug(string.Format(" - getRequests: {0}", JsonConvert.SerializeObject(getRequests)));
                requests = getRequests.Item1;
                sessionValid = getRequests.Item2;
            }
            catch (Exception exception)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                hasNetworkIssue = true;
            }

            Requests = requests.ToArray().ConvertToViewModels();
            AsyncLoggerDebug(string.Format(" - Requests: {0}", JsonConvert.SerializeObject(Requests)));
            var totalPages = PageHelper.GetTotalPages(Requests.Count);
            PaginationPage = new DrwsPagination(this, totalPages);
            _currentPage = 1;
            UpdateTable();

            progressBar.Close();
            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                reconnectionMessageBox.Show();
            }
            else if(!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                reconnectionMessageBox.Show();
            }
            else
            {
                _mainWindow.CancelBlurBackground();
            }

            _isFirstTimeLoading = false;
            AsyncLoggerDebug("-");
        }

        private void RequestList_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "+");
            SessionData.ResetSessionTimer();

            var selectedRequest = (RequestModel)RequestList.SelectedItem;
            var isFromRoPending = selectedRequest.Status == Status.Pending;
            var IsEmailFlow = selectedRequest.DestinationId == 7 || selectedRequest.DestinationId == 8; // M365 || DWP
            var isDownloadable = selectedRequest.Status == Status.Approved;
            _mainWindow.SwitchDetailedPage(selectedRequest.Id, false, isDownloadable, Role.Requester, isDownloadable, isFromRoPending, false, true, true, IsEmailFlow);
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        private void RefreshButton_OnClick(object sender, RoutedEventArgs e)
        {
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
            progressBar.Show();

            _mainWindow.ReloadOrBackPage();

            progressBar.Close();
            _mainWindow.CancelBlurBackground();
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        private void CreateButton_OnClick(object sender, RoutedEventArgs e)
        {
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "+");
            SessionData.ResetSessionTimer();

            _mainWindow.NewRequestPage();
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        private void RequestList_OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "+");
            SessionData.ResetSessionTimer();
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        private async void SearchButton_OnClick(object sender, RoutedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
            progressBar.Show();

            var filterRequests = await FilterRequestsBySearchAndDate();
            var hasNetworkIssue = filterRequests.Item1;
            var sessionValid = filterRequests.Item2;

            progressBar.Close();
            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                reconnectionMessageBox.Show();
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                reconnectionMessageBox.Show();
            }
            else
            {
                _mainWindow.CancelBlurBackground();
            }
            AsyncLoggerDebug("-");
        }

        private async void DatePicker_OnSelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();

            if (_isFirstTimeLoading)
            {
                return;
            }
            if (!_isFirstDateChanging)
            {
                return;
            }
            _mainWindow.BlurBackground();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
            progressBar.Show();

            var senderDatePicker = (DatePicker)sender;
            switch (senderDatePicker.Name)
            {
                case "From":
                    var validFrom = PageHelper.ValidateFromDate(FromDate, ToDate);
                    if (FromDate == validFrom)
                    {
                        break;
                    }
                    else
                    {
                        _isFirstDateChanging = false;
                        FromDate = validFrom;
                        break;
                    }
                case "To":
                    var validTo = PageHelper.ValidateToDate(FromDate, ToDate);
                    if (ToDate == validTo)
                    {
                        break;
                    }
                    else
                    {
                        _isFirstDateChanging = false;
                        ToDate = validTo;
                        break;
                    }
            }

            var filterRequests = await FilterRequestsBySearchAndDate();
            var hasNetworkIssue = filterRequests.Item1;
            var sessionValid = filterRequests.Item2;

            progressBar.Close();
            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                reconnectionMessageBox.Show();
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                reconnectionMessageBox.Show();
            }
            else
            {
                _mainWindow.CancelBlurBackground();
            }

            _isFirstDateChanging = true;
            AsyncLoggerDebug("-");
        }

        private async void ClearButton_OnClick(object sender, RoutedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
            progressBar.Show();

            var hasNetworkIssue = false;
            var sessionValid = true;
            var requests = new List<ClientRequest>();
            try
            {
                var getRequests = await ApiHelper.GetRoPendingRequests();
                requests = getRequests.Item1;
                sessionValid = getRequests.Item2;
            }
            catch (Exception exception)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                hasNetworkIssue = true;
            }

            Requests = requests.ToArray().ConvertToViewModels();
            Requests = PageHelper.ReAssignFilteredRequestsIndex(Requests);
            var totalPages = PageHelper.GetTotalPages(Requests.Count);
            PaginationPage = new DrwsPagination(this, totalPages);
            _currentPage = 1;
            UpdateTable();
            SearchText = "";
            SetDefaultSearchDates();

            progressBar.Close();
            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                reconnectionMessageBox.Show();
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                reconnectionMessageBox.Show();
            }
            else
            {
                _mainWindow.CancelBlurBackground();
            }
            AsyncLoggerDebug("-");
        }

        private void RequestHeader_OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            var sortingHeader = (TextBlock)sender;
            var oldHeader = _lastHeaderClicked;
            if (oldHeader != null && sortingHeader.Text != oldHeader.Text)
            {
                UpdateSortIconVisibility(oldHeader, sortingHeader);
            }
            else
            {
                SetRelatedSortVisibility(sortingHeader, Visibility.Visible);
            }
            Requests = PageHelper.SortByHeader(Requests, sortingHeader,
                ref _lastHeaderClicked, ref _lastDirection);
            Requests = PageHelper.ReAssignFilteredRequestsIndex(Requests);
            UpdateTable();
            OnPropertyChanged("IconIsAscending");
            Log.Debug(methodName + "+");
        }

        private async void SearchTextBox_OnKeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SessionData.ResetSessionTimer();

                _mainWindow.BlurBackground();
                var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                progressBar.Show();

                var filterRequests = await FilterRequestsBySearchAndDate();
                var hasNetworkIssue = filterRequests.Item1;
                var sessionValid = filterRequests.Item2;

                progressBar.Close();
                if (hasNetworkIssue)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                }
                else if (!sessionValid)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }
                else
                {
                    _mainWindow.CancelBlurBackground();
                }
            }
        }

        #endregion EventMethods

        #region PrivateMethods

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private async Task<Tuple<bool, bool>> FilterRequestsBySearchAndDate()
        {
            var hasNetworkIssue = false;
            var sessionValid = true;
            var requests = new List<ClientRequest>();
            try
            {
                var searchRequests = await ApiHelper.SearchRoRequestPending(new RequestSearchWs
                {
                    SearchString = SearchTextBox.Text,
                    FromDate = FromDate,
                    ToDate = ToDate
                });
                requests = searchRequests.Item1;
                sessionValid = searchRequests.Item2;
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }

            Requests = requests.ToArray().ConvertToViewModels();
            if (Requests != null)
            {
                Requests = PageHelper.ReAssignFilteredRequestsIndex(Requests);
                var totalPages = PageHelper.GetTotalPages(Requests.Count);
                PaginationPage = new DrwsPagination(this, totalPages);
                _currentPage = 1;
                UpdateTable();
            }

            return new Tuple<bool, bool>(hasNetworkIssue, sessionValid);
        }

        private void UpdateSortIconVisibility(TextBlock oldHeader, TextBlock newHeader)
        {
            SetRelatedSortVisibility(oldHeader, Visibility.Hidden);
            SetRelatedSortVisibility(newHeader, Visibility.Visible);
        }

        private void SetRelatedSortVisibility(TextBlock header, Visibility visibility)
        {
            switch (header.Text)
            {
                case "Request Code":
                    RequestCodeSortVisibility = visibility;
                    break;

                case "Status":
                    StatusSortVisibility = visibility;
                    break;

                case "Approver":
                    ApproverSortVisibility = visibility;
                    break;

                case "Date Created":
                    DateCreatedSortVisibility = visibility;
                    break;

                case "Date of Expiry":
                    DateExpirySortVisibility = visibility;
                    break;
            }
        }

        private void SetDefaultSearchDates()
        {
            FromDate = DateTime.Today.AddMonths(-6);
            ToDate = DateTime.Today;
        }

        #endregion PrivateMethods

        #region BindingProperties

        private string _searchText;

        public string SearchText
        {
            get { return _searchText; }
            set
            {
                _searchText = value;
                OnPropertyChanged("SearchText");
            }
        }

        private Visibility _requestCodeSortVisibility;

        public Visibility RequestCodeSortVisibility
        {
            get { return _requestCodeSortVisibility; }
            set
            {
                _requestCodeSortVisibility = value;
                OnPropertyChanged("RequestCodeSortVisibility");
            }
        }

        private Visibility _statusSortVisibility;

        public Visibility StatusSortVisibility
        {
            get { return _statusSortVisibility; }
            set
            {
                _statusSortVisibility = value;
                OnPropertyChanged("StatusSortVisibility");
            }
        }

        private Visibility _approverSortVisibility;

        public Visibility ApproverSortVisibility
        {
            get { return _approverSortVisibility; }
            set
            {
                _approverSortVisibility = value;
                OnPropertyChanged("ApproverSortVisibility");
            }
        }

        private Visibility __dateCreatedSortVisibility;

        public Visibility DateCreatedSortVisibility
        {
            get { return __dateCreatedSortVisibility; }
            set
            {
                __dateCreatedSortVisibility = value;
                OnPropertyChanged("DateCreatedSortVisibility");
            }
        }

        private Visibility __dateExpirySortVisibility;

        public Visibility DateExpirySortVisibility
        {
            get { return __dateExpirySortVisibility; }
            set
            {
                __dateExpirySortVisibility = value;
                OnPropertyChanged("DateExpirySortVisibility");
            }
        }

        public bool IconIsAscending => _lastDirection == ListSortDirection.Ascending;

        private Page _paginationPage;

        public Page PaginationPage
        {
            get { return _paginationPage; }
            set
            {
                _paginationPage = value;
                OnPropertyChanged("PaginationPage");
            }
        }

        private ObservableCollection<RequestModel> _shownRequests;

        public ObservableCollection<RequestModel> ShownRequests
        {
            get { return _shownRequests; }
            set
            {
                _shownRequests = value;
                OnPropertyChanged("ShownRequests");
            }
        }

        private DateTime _fromDate;

        public DateTime FromDate
        {
            get { return _fromDate; }
            set
            {
                _fromDate = value;
                OnPropertyChanged("FromDate");
            }
        }

        private DateTime _toDate;

        public DateTime ToDate
        {
            get { return _toDate; }
            set
            {
                _toDate = value;
                OnPropertyChanged("ToDate");
            }
        }

        #endregion BindingProperties

        #region PublicMethods

        public void SetCurrentPage(int selectedPage)
        {
            _currentPage = selectedPage;
        }

        public void UpdateTable()
        {
            var lowestIndex = (_currentPage - 1) * 10;
            var highestIndex = (_currentPage) * 10 - 1;
            ShownRequests =
                new ObservableCollection<RequestModel>(Requests.Where(x =>
                    x.Index >= lowestIndex && x.Index <= highestIndex));
        }

        #endregion PublicMethods
    }
}
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Effects;
using KIPFileDecryption.Data;
using KIPFileDecryption.Enums;
using KIPFileDecryption.Interface;
using KIPFileDecryption.Models;
using KIPFileDecryption.View;
using KIPFileDecryption.ViewModel;
using Library;
using Library.Models;
using log4net;
using Menu = KIPFileDecryption.Enums.Menu;

namespace KIPFileDecryption
{
    /// <summary>
    /// Interaction logic for MainWindow.page
    /// </summary>
    public partial class MainWindow : Window, IMainWindow, INotifyPropertyChanged
    {
        public MainWindow(ILoginPage userAuthentication)
        {
            _userAuthentication = userAuthentication;
            InitializeComponent();
            DataContext = this;

            WindowMaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            RequestingPages.Clear();
            if (_currentUser.IsApprover)
                RequestingPages.AddRange(AoPages);
            if (_currentUser.IsRequester)
                RequestingPages.AddRange(RoPages);
            Pages = new ObservableCollection<MenuModel>(RequestingPages);
            CurrentMenu = Pages.First();
            CurrentPage = GetPage(CurrentMenu.Menu);
            GrayRectangleVisibility = Visibility.Hidden;
        }

        #region Properties

        public event PropertyChangedEventHandler PropertyChanged;

        private ILoginPage _userAuthentication;

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static readonly List<MenuModel> RequestingPages = new List<MenuModel>();

        private static readonly List<MenuModel> RoPages = new List<MenuModel>
        {
            new MenuModel()
            {
                Menu = Menu.RequestStatus, Display = Menu.RequestStatus.Display(),
                IconPath = "..\\Images\\Request Status V4.png"
            },
            new MenuModel()
            {
                Menu = Menu.RORequestHistory, Display = Menu.RORequestHistory.Display(),
                IconPath = "..\\Images\\RO Request History V4.png"
            }
        };

        private static readonly List<MenuModel> AoPages = new List<MenuModel>()
        {
            new MenuModel()
            {
                Menu = Menu.ApproveRequest, Display = Menu.ApproveRequest.Display(),
                IconPath = "..\\Images\\Approve Request V4.png"
            },
            new MenuModel()
            {
                Menu = Menu.AORequestHistory, Display = Menu.AORequestHistory.Display(),
                IconPath = "..\\Images\\AO Request History V4.png"
            }
        };

        private readonly User _currentUser = SessionData.User;
        private MenuModel CurrentMenu;
        private bool _canClose;

        #endregion Properties

        #region EventMethods

        private void ListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            CurrentMenu = (MenuModel)MainList.SelectedItem;
            CurrentPage = GetPage(CurrentMenu.Menu);
        }

        private void LogOutButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Properties.Clear();
            Hide();
            _userAuthentication.ShowLoginPage();
        }

        private void UIElement_OnMouseMove(object sender, MouseEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        private void UIElement_OnMouseUpOrDown(object sender, MouseButtonEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        private void MainWindow_OnClosing(object sender, CancelEventArgs e)
        {
            if (_canClose)
            {
                Application.Current.Properties.Clear();
                Application.Current.Shutdown();
            }
            else
            {
                e.Cancel = true;
            }
        }

        private void ScrollViewer_OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        private void TestButton_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            CurrentPage = new IntegrationTesting(this, this);
        }

        #endregion EventMethods

        #region PrivateMethods

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private Page GetPage(Menu menu)
        {
            switch (menu)
            {
                case Menu.RequestStatus:
                    return new RequestStatus(this, this);

                case Menu.RORequestHistory:
                    return new RoRequestHistory(this, this);

                case Menu.ApproveRequest:
                    return new ApproveRequest(this, this);

                case Menu.AORequestHistory:
                    return new AoRequestHistory(this, this);

                default:
                    throw new ArgumentOutOfRangeException(nameof(menu), menu, null);
            }
        }

        #endregion PrivateMethods

        #region PublicMethods

        public void SwitchDetailedPage(int requestId, bool isEditable, bool isDownloadable, Role role, bool isFromRoApproved, bool isFromRoPending, bool isNewUI, bool isOldUI, bool isNewROUI, bool isEmailFlow)
        {
            var input = new RequestDetailInput
            {
                MainWindow = this,
                RequestId = requestId,
                IsEditable = isEditable,
                IsDownloadable = isDownloadable,
                Role = role,
                IsFromRoApproved = isFromRoApproved,
                IsFromRoPending = isFromRoPending,
                Main = this,
                IsNewAOUI = isNewUI,
                IsOldAOUI = isOldUI,
                IsNewROUI = isNewROUI,
                IsEmailFlow = isEmailFlow,
            };
            CurrentPage = new RequestDetail(input);
        }

        public void ReloadOrBackPage()
        {
            CurrentPage = GetPage(CurrentMenu.Menu);
        }

        public void NewRequestPage()
        {
            CurrentPage = new NewRequest(this, this);
        }

        public void BlurBackground()
        {
            Effect = new BlurEffect
            {
                Radius = 2
            };
            GrayRectangleVisibility = Visibility.Visible;
            _canClose = false;
        }

        public void CancelBlurBackground()
        {
            this.Effect = null;
            GrayRectangleVisibility = Visibility.Hidden;
            _canClose = true;
            Focus();
        }

        public void RedirectToMainPage()
        {
            WindowCollection windCollect = OwnedWindows;
            foreach (Window window in windCollect)
            {
                window.Close();
            }

            CurrentMenu = Pages.First();
            MainList.SelectedItem = CurrentMenu;
            CurrentPage = GetPage(CurrentMenu.Menu);
            SessionData.SessionTimerStart();
        }

        #endregion PublicMethods

        #region BindingProperties

        private Page _currentPage;

        public Page CurrentPage
        {
            get { return _currentPage; }
            set
            {
                _currentPage = value;
                OnPropertyChanged("CurrentPage");
            }
        }

        private ObservableCollection<MenuModel> _pages;

        public ObservableCollection<MenuModel> Pages
        {
            get { return _pages; }
            set
            {
                _pages = value;
                OnPropertyChanged("Pages");
            }
        }

        private double _windowMaxHeight;

        public double WindowMaxHeight
        {
            get { return _windowMaxHeight; }
            set
            {
                _windowMaxHeight = value;
                OnPropertyChanged("WindowMaxHeight");
            }
        }

        private Visibility _grayRectangleVisibility;

        public Visibility GrayRectangleVisibility
        {
            get { return _grayRectangleVisibility; }
            set
            {
                _grayRectangleVisibility = value;
                OnPropertyChanged("GrayRectangleVisibility");
            }
        }

        #endregion BindingProperties
    }
}
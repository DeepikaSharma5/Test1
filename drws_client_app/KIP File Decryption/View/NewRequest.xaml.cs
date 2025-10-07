using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using KIPFileDecryption.Interface;
using KIPFileDecryption.Models;
using Library;
using Library.Models;
using log4net;
using Newtonsoft.Json;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using KIPFileDecryption.Interface;
using KIPFileDecryption.Models;
using Library;
using Library.Models;
using log4net;
using Newtonsoft.Json;
using System.IO.Compression;
using System.Runtime.ConstrainedExecution;
using System.Security.Cryptography;
using System.Text;
using System.Security.Cryptography.X509Certificates;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for NewRequest.xaml
    /// </summary>
    public partial class NewRequest : Page, INotifyPropertyChanged
    {
        private static void AsyncLoggerError(string state, [CallerMemberName] string name = "")
        {
            Log.Error(name + state);
        }
        private static void AsyncLoggerInfo(string state, [CallerMemberName] string name = "")
        {
            Log.Info(name + state);
        }
        private static void AsyncLoggerDebug(string state, [CallerMemberName] string name = "")
        {
            Log.Debug(name + state);
        }

        private bool _isUploadEnabled;
        private bool _isDetailsEnabled;
        private bool _isEmailFlowEnabled;
        private bool _isFgFlowEnabled;

        public bool IsUploadEnabled
        {
            get { return _isUploadEnabled; }
            set
            {
                _isUploadEnabled = value;
                OnPropertyChanged("IsUploadEnabled");
            }
        }

        public bool IsDetailsEnabled
        {
            get { return _isDetailsEnabled; }
            set
            {
                _isDetailsEnabled = value;
                OnPropertyChanged("IsDetailsEnabled");
            }
        }

        public bool IsEmailFlowEnabled
        {
            get { return _isEmailFlowEnabled; }
            set
            {
                _isEmailFlowEnabled = value;
                OnPropertyChanged("IsEmailFlowEnabled");
            }
        }

        public bool IsFgFlowEnabled
        {
            get { return _isFgFlowEnabled; }
            set
            {
                _isFgFlowEnabled = value;
                OnPropertyChanged("IsFgFlowEnabled");
            }
        }
        public NewRequest(IMainWindow mainWindow, MainWindow main)
        {
            InitializeComponent();

            SessionData.Network = EnumHelper.GetNetwork(ConfigurationManager.AppSettings["networkid"]);
            _mainWindow = mainWindow;
            _main = main;
            DataContext = this;
            _user = SessionData.User;
            _metadata = SessionData.AppSettingData;
            _manualPinInput = Convert.ToBoolean(ConfigurationManager.AppSettings["ManualPinInput"]);
            IsUploadEnabled = false;
            IsDetailsEnabled = false;

            FileObjects = new List<FileObject>();
            FilesView = new Files(mainWindow, main);
            FileFrameContent = FilesView;

            SubscribeToFilesViewButtonEvent();

            Purpose = "";
            Description = "";
            OtherDestination = "";
            OtherDestinationTextBoxVisibility = Visibility.Hidden;
            //IsLargeFile = false;

            AoDropdown.IsEditable = SessionData.AppSettingData.AODropdown == 0 ? true : false;
            AoDropdownStyle = SessionData.AppSettingData.AODropdown == 0 ? (Style)FindResource("ComboBoxEditStyle") : (Style)FindResource("ComboBoxStyle");
            PlaceholderStyle = SessionData.AppSettingData.AODropdown == 0 ? (Style)FindResource("PlaceholderEnabledStyle") : (Style)FindResource("PlaceholderDisabledStyle");
            ApproverVisibility = _user.VvipLevel == 1 ? Visibility.Hidden : Visibility.Visible;
            NotifyVisibility = _user.VvipLevel == 1 ? Visibility.Visible : Visibility.Hidden;
            MagnifyingGlassVisibility = ((ApproverVisibility == Visibility.Visible) && (SessionData.AppSettingData.AODropdown == 0)) ? Visibility.Visible : Visibility.Hidden;

            AoAboveSearchBarVisibility = Visibility.Hidden;
            NoAboveSearchBarVisibility = Visibility.Hidden;
            if (SessionData.AppSettingData.AODropdown == 0 && _user.VvipLevel < 2)
            {
                AoAboveSearchBarVisibility = _user.VvipLevel == 1 ? Visibility.Hidden : Visibility.Visible;
                NoAboveSearchBarVisibility = _user.VvipLevel == 1 ? Visibility.Visible : Visibility.Hidden;
            }

            if (_user.VvipLevel == 2)
            {
                VvipAo = "Not Applicable";
                AoDropdownVisibility = Visibility.Hidden;
                VvipAoVisibility = Visibility.Visible;
                PlaceholderStyle = (Style)FindResource("PlaceholderDisabledStyle");
                MagnifyingGlassVisibility = Visibility.Hidden;
            }
            else
            {
                VvipAo = "";
                AoDropdownVisibility = Visibility.Visible;
                VvipAoVisibility = Visibility.Hidden;
            }

            HideValidationMessage();
            ResetPage();
        }

        public void SubscribeToFilesViewButtonEvent()
        {
            var addFilesButton = FilesView.FindName("AddFilesButton") as Button;
            var deletedFilesButton = FilesView.FindName("DeleteFilesButton") as Button;

            if (addFilesButton != null)
            {
                addFilesButton.Click += (s, e) =>
                {
                    FileObjects = FilesView.GetFileObjects();
                };
            }

            if (deletedFilesButton != null)
            {
                deletedFilesButton.Click += (s, e) =>
                {
                    FileObjects = FilesView.GetFileObjects();
                };
            }
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private readonly IMainWindow _mainWindow;
        private MainWindow _main;
        private readonly User _user;
        private readonly AppSettingData _metadata;
        private readonly string _dropdownDefaultText = "Please Select";
        private CDMappingNames _cDMappingNames;
        private bool _manualPinInput;
        private MappingDetails MappingDetails { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        //private readonly string _roDeclareText =
        //    "I shall ensure that the decrypted file(s) are transferred via authorised Flash Guard to the approved system/network of equivalent or higher security classification. I shall also ensure that the file(s) are securely erased from the Flash Guard immediately after the transfer.";

        private int _fileCount;
        public int FileCount
        {
            get => _fileCount;
            set
            {
                _fileCount = value;
                OnPropertyChanged(nameof(_fileCount));
            }
        }
        private Files FilesView { get; set; }
        public List<FileObject> _fileObjects;
        public List<FileObject> FileObjects
        {
            get => _fileObjects;
            set
            {
                _fileObjects = value;
                FileCount = _fileObjects?.Count ?? 0;
                if (FileCount > 0)
                {
                    IsDetailsEnabled = true;
                }
                else
                {
                    IsDetailsEnabled = false;
                }
            }
        }
        private ObservableCollection<User> UserHistory = new ObservableCollection<User>();
        private ObservableCollection<User> OriginalAoUsers;
        public List<ComboBoxItem> EmptyComboBoxItems = new List<ComboBoxItem>();

        #endregion Properties

        #region EventMethods

        private async void NewRequest_OnLoaded(object sender, RoutedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();
            AsyncLoggerDebug(string.Format(" - SessionKey: {0}", "SessionKey"));

            _mainWindow.BlurBackground();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
            progressBar.Show();

            bool sessionValid;
            try
            {
                var getApproversResult = await ApiHelper.GetApprovers();
                AsyncLoggerDebug(string.Format(" - getApproversResult: {0}", JsonConvert.SerializeObject(getApproversResult)));
                OriginalAoUsers = new ObservableCollection<User>(getApproversResult.Item1);
                AsyncLoggerDebug(string.Format(" - OriginalAoUsers: {0}", JsonConvert.SerializeObject(OriginalAoUsers)));
                if (SessionData.AppSettingData.AODropdown == 0)
                {
                    String filterMsg = _user.VvipLevel == 1 ? "<No matching NO Found>" : "<No matching AO Found>";
                    ComboBoxItem cbItem = new ComboBoxItem
                    {
                        IsEnabled = false,
                        Content = filterMsg
                    };
                    EmptyComboBoxItems.Add(cbItem);

                    AsyncLoggerDebug(string.Format(" - History: {0}", Properties.Settings.Default.History));
                    if (Properties.Settings.Default.History != null)
                    {
                        UserHistory = new ObservableCollection<User>(Properties.Settings.Default.History);
                        if (OriginalAoUsers.Any(user => user.Name == UserHistory[0].Name))
                        {
                            AoUsers = UserHistory;
                        }
                        else
                        {
                            AoUsers = null;
                            AoDropdown.ItemsSource = EmptyComboBoxItems;
                        }

                    }
                    else
                    {
                        AoUsers = null;
                        AoDropdown.ItemsSource = EmptyComboBoxItems;
                    }
                }
                else
                {
                    AoUsers = OriginalAoUsers;
                }

                sessionValid = getApproversResult.Item2;
                AsyncLoggerDebug(string.Format(" - sessionValid: {0}", sessionValid));
                if (sessionValid)
                {
                    var getMappingDetails = await ApiHelper.GetMappingDetails();
                    MappingDetails = getMappingDetails.Item1;
                    sessionValid = getMappingDetails.Item2;
                    if (sessionValid)
                    {
                        var getCdMappingNames = await ApiHelper.GetCdmappingNames();
                        _cDMappingNames = getCdMappingNames.Item1;
                        sessionValid = getCdMappingNames.Item2;
                    }
                }
            }
            catch (Exception exception)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                progressBar.Close();
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                reconnectionMessageBox.Show();
                return;
            }
            //session invalid reconnection
            if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: sessionValid: {0}", sessionValid));
                progressBar.Close();
                var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                reconnectionMessageBox.Show();
                return;
            }

            Destinations = GetDestinationBasedOnClassification();
            Classifications = GetClassifications();
            Sensitivities = GetSensitivities();
            ClassFieldName = _cDMappingNames.ClassName;
            DesFieldName = _cDMappingNames.DesName;
            SenFieldName = _cDMappingNames.SenName;

            AoDropdown.SelectedIndex = -1;
            ClassificationDropDown.Text = "";
            DestinationDropDown.Text = _dropdownDefaultText;
            PersonalDataDropDown.Text = _dropdownDefaultText;

            progressBar.Close();
            _mainWindow.CancelBlurBackground();
            AsyncLoggerDebug("-");
        }

        private void CancelButton_OnClick(object sender, RoutedEventArgs e)
        {
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();

            var result = DrwsMessageBox.Show(_main, "", "Do you want to discard the request?", MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes)
            {
                _mainWindow.ReloadOrBackPage();
            }

            _mainWindow.CancelBlurBackground();
            Log.Debug(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        private void TextBox_OnTextChanged(object sender, TextChangedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        private void Dropdown_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            Destinations = GetDestinationBasedOnClassification();
        }

        private void DestinationDropDown_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            if (DestinationDropDown.SelectedItem != null)
            {
                var destination =
                    MappingDetails.Destinations.First(x =>
                        x.DisplayName == DestinationDropDown.SelectedItem.ToString());
                OtherDestinationTextBoxVisibility = destination.IsOthers
                    ? Visibility.Visible
                    : Visibility.Hidden;
                OtherDestination = "";
            }
            else
            {
                OtherDestinationTextBoxVisibility = Visibility.Hidden;
            }
        }

        /* private async void SubmitButton_OnClick(object sender, RoutedEventArgs e)
         {
             AsyncLoggerDebug("+");
             SessionData.ResetSessionTimer();

             _mainWindow.BlurBackground();
             FileObjects = FilesView.GetFileObjects();

             AsyncLoggerDebug(string.Format(" - vipLevel: {0}", _user.VvipLevel));
             //normal user
             if (_user.VvipLevel == 0)
             {
                 await SubmitRequestNormalUser();
                 return;
             }

             //VVIP user
             //if (ValidateCalculatedFileSize())
             //{
             //    await SubmitRequestVvipUser(true);
             //}
             //else
             //{
             //    await SubmitRequestVvipUser(false);
             //}
             await SubmitRequestVvipUser(true);
             AsyncLoggerDebug("-");
         }*/

        private async void SubmitButton_OnClick(object sender, RoutedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();
            FileObjects = FilesView.GetFileObjects();

            AsyncLoggerDebug(string.Format(" - SelectedDestination: {0}", SelectedDestination));
            if (SelectedDestination == "M365" || SelectedDestination == "DWP")
            {
                AsyncLoggerDebug(string.Format(" - vipLevel: {0}", _user.VvipLevel));
                //normal user
                if (_user.VvipLevel == 0)
                {
                    await SubmitRequestNormalUserV2();
                    return;
                }
                //await SubmitRequestVvipUserV2(true);  // implementation WIP
                AsyncLoggerDebug("-");
                return;
            }

            AsyncLoggerDebug(string.Format(" - vipLevel: {0}", _user.VvipLevel));
            //normal user
            if (_user.VvipLevel == 0)
            {
                await SubmitRequestNormalUser();
                return;
            }

            //VVIP user
            //if (ValidateCalculatedFileSize())
            //{
            //    await SubmitRequestVvipUser(true);
            //}
            //else
            //{
            //    await SubmitRequestVvipUser(false);
            //}
            await SubmitRequestVvipUser(true);
            AsyncLoggerDebug("-");
        }

        private async Task SubmitRequestNormalUser()
        {
            AsyncLoggerDebug("+");
            if (ValidateSubmission())
            {
                var result = DrwsMessageBox.Show(_main, "", "Confirm request submission?",
                    MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                {
                    var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                    progressBar.Show();

                    //create request
                    var createResult = await CreateRequest();
                    AsyncLoggerDebug(string.Format(" - createResult: {0}", JsonConvert.SerializeObject(createResult)));
                    var createSuccess = createResult.Item1;
                    var newRequestId = Convert.ToInt32(createResult.Item2);
                    var newRequestCode = createResult.Item3;
                    var newFileName = createResult.Item4;
                    var createNetworkFails = createResult.Item5;
                    var createSessionValid = createResult.Item6;
                    var createFailed = createResult.Item7;
                    if (createNetworkFails)
                    {
                        AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", createNetworkFails));
                        progressBar.Close();
                        var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                        reconnectionMessageBox.Show();
                        return;
                    }

                    if (!createSessionValid)
                    {
                        AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", createSessionValid));
                        progressBar.Close();
                        var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                        reconnectionMessageBox.Show();
                        return;
                    }

                    if (createFailed)
                    {
                        AsyncLoggerInfo(string.Format(" - Msg: CreateFailed: {0}", createFailed));
                        //todo update the message
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", "Please re-enter this page because one or more enum values have been changed.", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    if (createSuccess)
                    {
                        //add files metadata
                        var addResult = await AddFilesMetadata(newRequestId);
                        AsyncLoggerDebug(string.Format(" - addResult: {0}", JsonConvert.SerializeObject(addResult)));
                        var addSuccess = addResult.Item1;
                        var sessionValid = addResult.Item2;
                        var addMetadataNetworkFails = addResult.Item3;
                        var hashSuccess = addResult.Item4;
                        if (!hashSuccess)
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: Hash: {0}, CreateRequest: {1}", hashSuccess, createSuccess));
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", string.Format("{0}", SessionData.CloseFileMsg), MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                        }
                        else if (addMetadataNetworkFails)
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: Network: {0}, CreateRequest: {1}", addMetadataNetworkFails, createSuccess));
                            progressBar.Close();
                            var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                            reconnectionMessageBox.Show();
                        }
                        else if (!sessionValid)
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: Session: {0}, CreateRequest: {1}", sessionValid, createSuccess));
                            progressBar.Close();
                            var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                            reconnectionMessageBox.Show();
                        }
                        else if (addSuccess)
                        {
                            //Start multiple thread, the first thread is GetGeCert
                            string tempFolderPath =
                                Path.Combine(Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\temp\uploads\"), newRequestCode);
                            FileHelper.CreateTempFolder(tempFolderPath);
                            var getGeCertParam = new UploadFilesParam()
                            {
                                ProgressBar = progressBar,
                                RequestParam = new RequestParam
                                {
                                    RequestId = newRequestId,
                                    RequestCode = newRequestCode,
                                    FileName = newFileName,
                                    TempFolderPath = tempFolderPath
                                }
                            };
                            Thread newThread = new Thread(AsyncGetGeCert);
                            newThread.Start(getGeCertParam);
                        }
                        else
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: AddMetaData: {0}", addSuccess));
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.AddMetaDataError), MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                        }
                    }
                    else
                    {
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", newRequestId.ToString(), MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                    }
                }
                else
                {
                    _mainWindow.CancelBlurBackground();
                }
            }
            else
            {
                _mainWindow.CancelBlurBackground();
            }
            AsyncLoggerDebug("-");
        }

        private async Task SubmitRequestVvipUser(bool uploadAsCopy)
        {
            AsyncLoggerDebug("+");
            if (ValidateSubmission())
            {
                var result = DrwsMessageBox.Show(_main, "", "Confirm request submission?",
                    MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                {
                    //card pin input
                    var cardPin = "";
                    if (_manualPinInput)
                    {
                        //smart card pin input
                        var userPinInputResult = UserPinInput.ShowUserPinInput(_main);
                        cardPin = userPinInputResult.Item2;
                        if (userPinInputResult.Item1 == MessageBoxResult.Cancel)
                        {
                            _mainWindow.CancelBlurBackground();
                            return;
                        }

                        var checkPassword = PkiHelper.CheckPassword(cardPin);
                        if (!checkPassword)
                        {
                            DrwsMessageBox.Show(_main, "", SessionData.InvalidCardPinErrorMsg, MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                            return;
                        }
                    }

                    var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                    progressBar.Show();

                    //create request
                    var createResult = await CreateRequest();
                    AsyncLoggerDebug(string.Format(" - createResult: {0}", JsonConvert.SerializeObject(createResult)));
                    var createSuccess = createResult.Item1;
                    var newRequestId = Convert.ToInt32(createResult.Item2);
                    var newRequestCode = createResult.Item3;
                    var newFileName = createResult.Item4;
                    var createNetworkFails = createResult.Item5;
                    var createSessionValid = createResult.Item6;
                    var createFailed = createResult.Item7;
                    if (createNetworkFails)
                    {
                        AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", createNetworkFails));
                        progressBar.Close();
                        var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                        reconnectionMessageBox.Show();
                        return;
                    }

                    if (!createSessionValid)
                    {
                        AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", createSessionValid));
                        progressBar.Close();
                        var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                        reconnectionMessageBox.Show();
                        return;
                    }

                    if (createFailed)
                    {
                        AsyncLoggerInfo(string.Format(" - Msg: CreateRequest: {0}", createFailed));
                        //todo update the message
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", "Please re-enter this page because one or more enum values have been changed.", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    if (createSuccess)
                    {
                        //add files metadata
                        var addResult = await AddFilesMetadata(newRequestId);
                        AsyncLoggerDebug(string.Format(" - addResult: {0}", JsonConvert.SerializeObject(addResult)));
                        var addSuccess = addResult.Item1;
                        var sessionValid = addResult.Item2;
                        var addMetadataNetworkFails = addResult.Item3;
                        var hashSuccess = addResult.Item4;
                        if (!hashSuccess)
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: Hash: {0}, CreateRequest: {1}", hashSuccess, createSuccess));
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", string.Format("{0}", SessionData.CloseFileMsg), MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                        }
                        else if (addMetadataNetworkFails)
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: Network: {0}, CreateRequest: {1}", addMetadataNetworkFails, createSuccess));
                            progressBar.Close();
                            var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                            reconnectionMessageBox.Show();
                        }
                        else if (!sessionValid)
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: Session: {0}, CreateRequest: {1}", sessionValid, createSuccess));
                            progressBar.Close();
                            var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                            reconnectionMessageBox.Show();
                        }
                        else if (addSuccess)
                        {
                            //Start multiple thread, the first thread is vvip sign encrypt files
                            string tempFolderPath =
                                Path.Combine(Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\temp\uploads\"), newRequestCode);
                            FileHelper.CreateTempFolder(tempFolderPath);
                            var vvipParam = new VvipParam()
                            {
                                ProgressBar = progressBar,
                                RequestId = newRequestId,
                                RequestCode = newRequestCode,
                                ZipName = newFileName,
                                FolderPath = tempFolderPath,
                                FileList = FileObjects,
                                UserPin = cardPin,
                                UploadAsFile = uploadAsCopy
                            };
                            Thread newThread = new Thread(AsyncGetAsCert);
                            newThread.Start(vvipParam);
                        }
                        else
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: AddMetaData: {0}", addSuccess));
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.AddMetaDataError), MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                        }
                    }
                    else
                    {
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", newRequestId.ToString(), MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                    }
                }
                else
                {
                    _mainWindow.CancelBlurBackground();
                }
            }
            else
            {
                _mainWindow.CancelBlurBackground();
            }
            AsyncLoggerDebug("-");
        }


        private async Task SubmitRequestNormalUserV2()
        {
            AsyncLoggerDebug("+");
            if (ValidateSubmission())
            {
                var result = DrwsMessageBox.Show(_main, "", "Confirm request submission?",
                    MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                {
                    var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                    progressBar.Show();


                    // Check total files size < data_bridge_size_limit
                    bool isValid = ValidateCalculatedFileSize();

                    if (isValid)
                    {
                        // request fields
                        AsyncLoggerDebug("+");
                        var requesterId = _user.Id;
                        var classification = MappingDetails.Classifications.First(x => x.DisplayName == SelectedClassification);
                        var destination = MappingDetails.Destinations.First(x => x.DisplayName == SelectedDestination);
                        var sensitivity = MappingDetails.Sensitivities.First(x => x.DisplayName == SelectedSensitivity);
                        var approverId = _user.VvipLevel == 0 ? SelectedAo.Id : _user.Id;
                        var approverName = _user.VvipLevel == 0 ? SelectedAo.Name : _user.Name;
                        var vipApproverId = _user.VvipLevel == 1 ? SelectedAo.Id : 0;
                        var approverUnit = _user.VvipLevel == 0 ? SelectedAo.Unit : _user.Unit;
                        var newRequest = new Request
                        {
                            RequesterId = requesterId,
                            ApproverId = approverId,
                            Purpose = Purpose,
                            ClassificationId = classification.Id,
                            DestinationId = destination.Id,
                            OtherDestination = OtherDestination,
                            NoOfFiles = FileObjects.Count,
                            SensitivityId = sensitivity.Id,
                            VipApproverId = vipApproverId,
                            Encryption = SessionData.AppSettingData.Encryption
                        };
                        AsyncLoggerDebug(string.Format(" - newRequest: {0}", JsonConvert.SerializeObject(newRequest)));

                        // Get RO UPN from client machine
                        var getCurrentUserName = await SsoHelper.GetCurrentUserName();
                        if (!getCurrentUserName.Item1)
                        {
                            AsyncLoggerInfo(string.Format(" - UPN Retrival status: {0}", getCurrentUserName.Item1));
                            await Dispatcher.BeginInvoke(new Action(() =>
                            {
                                progressBar.Close();
                                DrwsMessageBox.Show(_main, "", string.Format("Error Retrieving User UPN"), MessageBoxButton.OK);
                                _mainWindow.CancelBlurBackground();
                            }));
                        }
                        else
                        {
                            var retrievedUPN = getCurrentUserName.Item2;
                            AsyncLoggerDebug($"- UPN Retrieved: {retrievedUPN}");
                        }

                        // 1.8 Sign request fields
                        string jsonOriginalRequestFields = JsonConvert.SerializeObject(newRequest);         // send to WS
                        AsyncLoggerDebug($"- Request Fields: {jsonOriginalRequestFields}");

                        byte[] originalRequestFields = Encoding.UTF8.GetBytes(jsonOriginalRequestFields);
                        AsyncLoggerDebug($"- Request Fields [bytes]: {originalRequestFields}");
                        AsyncLoggerDebug($"- Request Fields [bytes]: {BitConverter.ToString(originalRequestFields)}");
                        //var signedObject = PkiHelper.SignBytes(originalRequestFields, "", false);       // converted from PkiHelper.SignStream
                        PkiResult signRequestFieldsResponse = null;
                        PublicKey RoNr_public = null;

                        using (var ms = new MemoryStream(originalRequestFields))
                        {
                            var signedObject = PkiHelper.SignStream(ms, "", false);

                            signRequestFieldsResponse = signedObject.Item1;
                            RoNr_public = signedObject.Item2;
                        }

                        bool isVerified = false;
                        using (var ms = new MemoryStream(originalRequestFields))
                        {
                            isVerified = CryptoHelper.VerifySignature(ms, RoNr_public, signRequestFieldsResponse.Data);

                        }
                        AsyncLoggerDebug($"- isVerified: {isVerified}");

                        if (signRequestFieldsResponse.HasError)
                        {
                            await Dispatcher.BeginInvoke(new Action(() =>
                            {
                                progressBar.Close();
                                DrwsMessageBox.Show(_main, "", string.Format("Error: {0}", signRequestFieldsResponse.ErrorMessage), MessageBoxButton.OK);
                                _mainWindow.CancelBlurBackground();
                            }));
                        }

                        byte[] signedRequestFields = signRequestFieldsResponse.Data;
                        AsyncLoggerDebug($"- Signed Request Fields [bytes]: {signedRequestFields}");
                        string base64SigReqFields = Convert.ToBase64String(signedRequestFields);         // send to WS
                        AsyncLoggerDebug($"- Signed Request Fields: {base64SigReqFields}");

                        // 1.4 Sign each file with RONR cert
                        var EncFileData = new List<V2FileData>();
                        var SignedFileData = new List<V2FileData>();
                        byte[] FILEKEY = CryptoHelper.GenerateSymmetricKey();   // function has obsolete classes from cryptography CryptoServiceProvider (CSP)
                        byte[] IV = CryptoHelper.GenerateIv();                  // Require modernising

                        using (var aes = Aes.Create())
                        {
                            aes.KeySize = 256;
                            aes.Mode = CipherMode.CBC;
                            aes.Padding = PaddingMode.PKCS7;

                            aes.Key = FILEKEY;
                            aes.IV = IV;

                            AsyncLoggerDebug($"- Generated File Key (FK): {BitConverter.ToString(FILEKEY)}");  // testing only
                            AsyncLoggerDebug($"- Generated IV : {BitConverter.ToString(IV)}");                 // testing only

                            var encryptor = aes.CreateEncryptor();


                            foreach (var fileObject in FileObjects)
                            {
                                if (!File.Exists(fileObject.PathAndName))
                                {
                                    AsyncLoggerDebug($"- File not found: {fileObject.PathAndName}");
                                    continue;
                                }

                                byte[] originalFileData = File.ReadAllBytes(fileObject.PathAndName);
                                string base64OriginalFileData = Convert.ToBase64String(originalFileData);   // for API transfer
                                AsyncLoggerDebug($"- File Data in Bytes: {BitConverter.ToString(originalFileData)}");
                                AsyncLoggerDebug($"- File Data in base64: {base64OriginalFileData}");

                                // sign file data
                                var signedRoObject = PkiHelper.SignBytes(originalFileData, "", false);
                                byte[] signedWithRoNr = signedRoObject.Item1.Data;
                                AsyncLoggerDebug($"- Signed File Data [bytes]: {signedWithRoNr}");
                                string signedWithRoNrBase64 = Convert.ToBase64String(signedWithRoNr);

                                // encrypt file data
                                byte[] encryptedFileData;

                                using (var ms = new MemoryStream())
                                using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                                {
                                    cs.Write(originalFileData, 0, originalFileData.Length);
                                    cs.FlushFinalBlock();
                                    encryptedFileData = ms.ToArray();
                                }

                                string encryptedFileDataBase64 = Convert.ToBase64String(encryptedFileData);
                                AsyncLoggerDebug($"- File Name: {fileObject.Name}");
                                AsyncLoggerDebug($"- Encrypted File Data base64: {encryptedFileDataBase64}");
                                AsyncLoggerDebug($"- Signed File Data base64: {signedWithRoNrBase64}");

                                EncFileData.Add(new V2FileData
                                {
                                    FileName = fileObject.Name + fileObject.Type,
                                    Data = encryptedFileData
                                });

                                SignedFileData.Add(new V2FileData
                                {
                                    FileName = fileObject.Name, // + fileObject.Type,
                                    Data = signedWithRoNr
                                });
                            }
                            AsyncLoggerDebug($"- List of Encrypted File Data: {EncFileData}");
                            AsyncLoggerDebug($"- List of Signed File Data: {SignedFileData}");
                        }

                        // Encrypt filekey with AO GE cert 
                        var base64AoEncryptedKey = "";
                        var sessionValid = true;
                        try
                        {
                            var getAOCert = await ApiHelper.GetCert(new GetCert     // AO public cert from AD
                            {
                                UserId = SelectedAo.Id,
                                CertType = CertType.GE.ToString()
                            });
                            AsyncLoggerDebug(string.Format(" - getCert: {0}", JsonConvert.SerializeObject(getAOCert)));
                            var AoCert = getAOCert.Item1;
                            sessionValid = getAOCert.Item2;

                            byte[] encryptedKey = null;
                            var AoCertX509 = CryptoHelper.GetGePublicCert(AoCert);

                            if (newRequest.Encryption == 1)
                            {
                                // EncryptKeyOAEP(key, cert)
                                encryptedKey = CryptoHelper.EncryptSymmetricKeyOAEP(AoCertX509, FILEKEY);
                            }
                            else
                            {
                                // EncryptKey(key, cert)
                                encryptedKey = CryptoHelper.EncryptSymmetricKey(AoCertX509, FILEKEY);
                            }
                            base64AoEncryptedKey = Convert.ToBase64String(encryptedKey);    // convert to base64 to send to WS 
                        }
                        catch (Exception e)
                        {
                            AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                        }

                        if (!sessionValid)
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", sessionValid));
                            await Dispatcher.BeginInvoke(new Action(() =>
                            {
                                progressBar.Close();
                                var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                                reconnectionMessageBox.Show();
                            }));
                        }

                        // Sign filekey with WS GE cert
                        var base64WsEncryptedKey = "";
                        sessionValid = true;
                        try
                        {
                            var getWsGeCert = await ApiHelper.GetWsGeCert();    // using Ws Nr cert temporarily, change to Ws Ge once WS GE Cert is available
                            AsyncLoggerDebug(string.Format(" - getWsGeCert: {0}", JsonConvert.SerializeObject(getWsGeCert)));
                            var WsGeCert = getWsGeCert.Item1;
                            sessionValid = getWsGeCert.Item2;

                            byte[] encryptedKey = null;
                            var WsGeCertX509 = CryptoHelper.GetGePublicCert(WsGeCert);

                            if (newRequest.Encryption == 1)
                            {
                                // EncryptKeyOAEP(key, cert)
                                encryptedKey = CryptoHelper.EncryptSymmetricKeyOAEP(WsGeCertX509, FILEKEY);
                            }
                            else
                            {
                                // EncryptKey(key, cert)
                                encryptedKey = CryptoHelper.EncryptSymmetricKey(WsGeCertX509, FILEKEY);
                            }
                            base64WsEncryptedKey = Convert.ToBase64String(encryptedKey);    // convert to base64 to send to WS 
                        }
                        catch (Exception e)
                        {
                            AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                        }

                        if (!sessionValid)
                        {
                            AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", sessionValid));
                            await Dispatcher.BeginInvoke(new Action(() =>
                            {
                                progressBar.Close();
                                var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                                reconnectionMessageBox.Show();
                            }));
                        }

                        // zip encfiles, signed(files), AO(fk), WS(fk)
                        byte[] finalZipData;

                        using (var zipStream = new MemoryStream())
                        {
                            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                            {
                                // Add encrypted files
                                foreach (var file in EncFileData)
                                {
                                    var entry = archive.CreateEntry($"Encrypted/{file.FileName}");
                                    using (var entryStream = entry.Open())
                                    using (var dataStream = new MemoryStream(file.Data))
                                        dataStream.CopyTo(entryStream);
                                }

                                // Add signed files
                                foreach (var file in SignedFileData)
                                {
                                    var entry = archive.CreateEntry($"Signed/{file.FileName}.sig");
                                    using (var entryStream = entry.Open())
                                    using (var dataStream = new MemoryStream(file.Data))
                                        dataStream.CopyTo(entryStream);
                                }

                                // Add encrypted keys
                                var aoKeyEntry = archive.CreateEntry("Keys/AOfk.key");
                                using (var keyStream = aoKeyEntry.Open())
                                {
                                    byte[] aoKeyBytes = Convert.FromBase64String(base64AoEncryptedKey);
                                    keyStream.Write(aoKeyBytes, 0, aoKeyBytes.Length);
                                }

                                var wsKeyEntry = archive.CreateEntry("Keys/WSfk.key");
                                using (var keyStream = wsKeyEntry.Open())
                                {
                                    byte[] wsKeyBytes = Convert.FromBase64String(base64WsEncryptedKey);
                                    keyStream.Write(wsKeyBytes, 0, wsKeyBytes.Length);
                                }

                                var ivKeyEntry = archive.CreateEntry("Keys/Iv.key");
                                using (var keyStream = ivKeyEntry.Open())
                                {
                                    byte[] ivBytes = IV;
                                    keyStream.Write(ivBytes, 0, ivBytes.Length);
                                }
                            }

                            finalZipData = zipStream.ToArray();
                        }
                        string base64ZippedPayload = Convert.ToBase64String(finalZipData);
                        string base64Iv = Convert.ToBase64String(IV);

                        // create newV2Request 
                        var newV2Request = new V2Request
                        {
                            ZippedData = base64ZippedPayload,
                            RequestFields = newRequest,
                            SignedReqFields = base64SigReqFields,
                            //IvString = base64Iv
                        };

                        var results = await ApiHelper.v2CreateFileRequest(newV2Request);
                        await Dispatcher.BeginInvoke(new Action(() =>
                        {
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", "Request has been submitted.", MessageBoxButton.OK);
                            _mainWindow.ReloadOrBackPage();
                            _mainWindow.CancelBlurBackground();
                        }));
                    }
                    else
                    {
                        _mainWindow.CancelBlurBackground();
                    }

                }
                else
                {
                    _mainWindow.CancelBlurBackground();
                }
            }
            else
            {
                _mainWindow.CancelBlurBackground();
            }
            AsyncLoggerDebug("-");
        }

        private bool ValidateCalculatedFileSize()
        {
            var isValid = false;
            var totalSize = 0.0;
            foreach (var fileObject in FileObjects)
            {
                totalSize += fileObject.Size;
            }

            if (totalSize <= _metadata.MaxFileSize)
            {
                isValid = true;
            }

            return isValid;
        }

        private void LargeFileCheckBox_OnChecked(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        private void LargeFileCheckBox_OnUnchecked(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        private void RadioButton_Checked(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();

        }
        private void FileCheckbox_Checked(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }
        private void AddFileButton_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }
        private void RemoveFilesButton_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        #endregion EventMethods

        #region PrivateMethods

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private string[] GetDestinationBasedOnClassification()
        {
            var result = new List<string>();

            try
            {
                string classificationName;
                if (MappingDetails == null)
                {
                    return result.ToArray();
                }

                if (ClassificationDropDown.SelectedItem == null)
                {
                    result = MappingDetails.Destinations.OrderBy(x => x.SortOrder).Select(x => x.DisplayName).Where(name => IsEmailFlowEnabled ? name == "M365" || name == "DWP" : name != "M365" && name != "DWP").ToList();
                }
                else
                {
                    classificationName = ClassificationDropDown.SelectedItem.ToString();
                    var classification = MappingDetails.Classifications.FirstOrDefault(x => x.DisplayName == classificationName);
                    if (classification != null)
                    {
                        var mapping = MappingDetails.CdMappings.FirstOrDefault(x => x.ClassificationID == classification.Id);
                        if (mapping != null)
                        {
                            result = mapping.DestinationID.Select(id => MappingDetails.Destinations.FirstOrDefault(x => x.Id == id).DisplayName).Where(name => IsEmailFlowEnabled ? name == "M365" || name == "DWP" : name != "M365" && name != "DWP").ToList();
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Info($"{new StackTrace().GetFrame(0).GetMethod().Name}: {e.Message}");
            }

            return result.ToArray();
        }

        private string[] GetSensitivities()
        {
            var result = MappingDetails.Sensitivities.OrderBy(x => x.SortOrder).Select(x => x.DisplayName).ToArray();

            return result;
        }

        private string[] GetClassifications()
        {
            var result = MappingDetails.Classifications.OrderBy(x => x.SortOrder).Select(x => x.DisplayName).ToArray();
            return result;
        }

        private async Task<Tuple<bool, string, string, string, bool, bool, bool>> CreateRequest()
        {
            AsyncLoggerDebug("+");
            bool hasNetworkIssue = false;
            bool sessionValid = true;
            var createFailed = false;
            var classification = MappingDetails.Classifications.First(x => x.DisplayName == SelectedClassification);
            var destination = MappingDetails.Destinations.First(x => x.DisplayName == SelectedDestination);
            var sensitivity = MappingDetails.Sensitivities.First(x => x.DisplayName == SelectedSensitivity);
            var approverId = _user.VvipLevel == 0 ? SelectedAo.Id : _user.Id;
            var approverName = _user.VvipLevel == 0 ? SelectedAo.Name : _user.Name;
            var vipApproverId = _user.VvipLevel == 1 ? SelectedAo.Id : 0;
            var approverUnit = _user.VvipLevel == 0 ? SelectedAo.Unit : _user.Unit;
            var decryptionMode = IsEmailFlowEnabled ? 1 : 2;
            var newRequest = new Request
            {
                ApproverId = approverId,
                Purpose = Purpose,
                ClassificationId = classification.Id,
                DestinationId = destination.Id,
                OtherDestination = OtherDestination ?? "",
                NoOfFiles = FileObjects.Count,
                SensitivityId = sensitivity.Id,
                VipApproverId = vipApproverId,
                Encryption = SessionData.AppSettingData.Encryption,
                DecryptionMode = decryptionMode
            };

            AsyncLoggerDebug(string.Format(" - newRequest: {0}", JsonConvert.SerializeObject(newRequest)));
            bool createSuccess = false;
            int newRequestId = 0;
            try
            {
                var result = await ApiHelper.CreateRequest(newRequest);
                AsyncLoggerDebug(string.Format(" - result: {0}", JsonConvert.SerializeObject(result)));
                createSuccess = result.Item1;
                newRequestId = Convert.ToInt32(result.Item2);
                sessionValid = result.Item3;
                createFailed = result.Item4;
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }

            if (!createSuccess || createFailed)
            {
                AsyncLoggerInfo(string.Format(" - Msg: CreateSuccess: {0}, CreateFailed: {1}", createSuccess, createFailed));
                return new Tuple<bool, string, string, string, bool, bool, bool>(createSuccess, newRequestId.ToString(), "",
                    "", hasNetworkIssue, sessionValid, createFailed);
            }

            string requestCode = "";
            string fileName = "";
            try
            {
                var getRequestApiReturn = await ApiHelper.GetRequestByRequestId(newRequestId);
                AsyncLoggerDebug(string.Format(" - getRequestApiReturn: {0}", JsonConvert.SerializeObject(getRequestApiReturn)));
                sessionValid = getRequestApiReturn.Item2;
                var newRequestFromDb = getRequestApiReturn.Item1;
                requestCode = newRequestFromDb.RequestCode;
                fileName = newRequestFromDb.FileName;
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, string, string, string, bool, bool, bool>(createSuccess, newRequestId.ToString(),
                requestCode, fileName, hasNetworkIssue, sessionValid, createFailed);
        }

        private async Task<Tuple<bool, bool, bool, bool>> AddFilesMetadata(int requestId)
        {
            AsyncLoggerDebug("+");
            var result = true;
            var hasNetworkIssue = false;
            var sessionValid = true;
            var hashSuccess = true;
            foreach (var file in FileObjects)
            {
                try
                {
                    var fileHash = UtilsHelper.GetFileHash(file.PathAndName);
                    var newMetaData = new MetaData
                    {
                        Name = file.Name + file.Type,
                        RequestId = requestId,
                        Size = file.Size,
                        FileHash = fileHash
                    };

                    AsyncLoggerDebug(string.Format(" - newMetaData: {0}", JsonConvert.SerializeObject(newMetaData)));
                    try
                    {
                        var addResult = await ApiHelper.AddFileMetadataAsync(newMetaData);
                        AsyncLoggerDebug(string.Format(" - addResult: {0}", JsonConvert.SerializeObject(addResult)));
                        result = addResult.Item1;
                        sessionValid = addResult.Item2;
                    }
                    catch (Exception e)
                    {
                        AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                        hasNetworkIssue = true;
                    }
                }
                catch (Exception e)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                    hashSuccess = false;
                }

                if (!result || !sessionValid || hasNetworkIssue || !hashSuccess)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: Result: {0}, SessionValid: {1}, NetworkIssue: {2}, HashSuccess: {3}", result, sessionValid, hasNetworkIssue, hashSuccess));
                    break;
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, bool, bool, bool>(result, sessionValid, hasNetworkIssue, hashSuccess);
        }

        private bool ValidateSubmission()
        {
            HideValidationMessage();

            var missingFields = new List<string>();
            if (_user.VvipLevel != 2 && (AoDropdown.Text == _dropdownDefaultText || SelectedAo == null || SelectedAo.Id == 0))
            {
                if (_user.VvipLevel == 1)
                {
                    missingFields.Add("Notifying Officer");
                    AoValidationVisibility = Visibility.Visible;
                }
                else
                {
                    missingFields.Add("Approving Officer");
                    AoValidationVisibility = Visibility.Visible;
                }
            }

            if (ClassificationDropDown.Text == _dropdownDefaultText ||
                ClassificationDropDown.SelectedItem == null)
            {
                missingFields.Add("Classification");
                ClassificationValidationVisibility = Visibility.Visible;
            }

            if (DestinationDropDown.Text == _dropdownDefaultText ||
                DestinationDropDown.SelectedItem == null)
            {
                missingFields.Add("Destination");
                DestinationValidationVisibility = Visibility.Visible;
            }

            if (DestinationDropDown.SelectedItem != null)
            {
                var destination =
                    MappingDetails.Destinations.First(x => x.DisplayName == DestinationDropDown.SelectedItem.ToString());
                if (destination.IsOthers && string.IsNullOrWhiteSpace(OtherDestination))
                {
                    missingFields.Add("Other Destination");
                    OtherDestinationValidationVisibility = Visibility.Visible;
                }
            }

            if (PersonalDataDropDown.Text == _dropdownDefaultText ||
                PersonalDataDropDown.SelectedItem == null)
            {
                missingFields.Add("Contain Personal Data");
                PersonalDataValidationVisibility = Visibility.Visible;
            }

            if (string.IsNullOrWhiteSpace(PurposeTextBox.Text))
            {
                missingFields.Add("Purpose of File Decryption");
                PurposeValidationVisibility = Visibility.Visible;
            }

            if (missingFields.Any())
            {
                var validationMessageBox = new ValidationMessageBox(missingFields, _main);
                validationMessageBox.ShowDialog();
                return false;
            }

            if (FileObjects.Count == 0)
            {
                DrwsMessageBox.Show(_main, "", "Please select at least one file to be decrypted.", MessageBoxButton.OK);
                return false;
            }

            if (_user.VvipLevel != 2)
            {
                Properties.Settings.Default.History = new List<User>();
                Properties.Settings.Default.History.Add(SelectedAo);
                Properties.Settings.Default.Save();
            }

            return true;
        }

        private async void AsyncGetGeCert(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (UploadFilesParam)input;

            //get AO public cert from AD
            var hasNetworkIssue = false;
            var success = true;
            var sessionValid = true;
            var cert = "";
            var exception = false;
            try
            {
                var getCert = await ApiHelper.GetCert(new GetCert
                {
                    UserId = SelectedAo.Id,
                    CertType = CertType.GE.ToString()
                });
                AsyncLoggerDebug(string.Format(" - getCert: {0}", JsonConvert.SerializeObject(getCert)));
                cert = getCert.Item1;
                sessionValid = getCert.Item2;
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                exception = true;
                hasNetworkIssue = true;
                success = false;
            }
            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", sessionValid));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (string.IsNullOrEmpty(cert))
            {
                AsyncLoggerInfo(string.Format(" - Msg: CertValid: {0}", string.IsNullOrEmpty(cert)));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsRichTextMessageBox.InvalidCertError(_main);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else if (!success)
            {
                AsyncLoggerInfo(string.Format(" - Msg: GetGECert: {0}", success));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    if (!exception)
                    {
                        DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.GetGeCertError), MessageBoxButton.OK);
                    }
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                //new thread to encrypt files
                var singEncryptParam = new SignEncryptParam
                {
                    FileList = FileObjects,
                    ZipName = inputParam.RequestParam.FileName,
                    FolderPath = inputParam.RequestParam.TempFolderPath,
                    Cert = cert,
                    HasSign = false,
                    UserPin = "",
                    ProgressBar = inputParam.ProgressBar,
                    RequestParam = inputParam.RequestParam,
                };
                Thread newThread = new Thread(AsyncSignEncryptFiles);
                newThread.Start(singEncryptParam);
            }
            AsyncLoggerDebug("-");
        }

        private void AsyncSignEncryptFiles(object input)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            var inputParam = (SignEncryptParam)input;
            var success = false;
            var exception = false;
            var errorMsg = "";
            try
            {
                var singEncryptResult = FileHelper.SignEncryptFiles(inputParam.FileList, inputParam.ZipName,
                    inputParam.FolderPath, inputParam.Cert, inputParam.HasSign, inputParam.UserPin, false, inputParam.RequestParam.Encryption);
                Log.Debug(string.Format(" - singEncryptResult: {0}", JsonConvert.SerializeObject(singEncryptResult)));
                success = singEncryptResult.Item1;
                errorMsg = singEncryptResult.Item2;
            }
            catch (Exception e)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    exception = true;
                    Log.Error(string.Format(" Method: {0} Error: {1}", methodName, e.Message));
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.GESignEncryptError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }

            if (!success)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    if (!exception)
                    {
                        Log.Error(string.Format(" Method: {0} Error: {1}", methodName, errorMsg));
                        DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.GESignEncryptError), MessageBoxButton.OK);
                    }
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    //new thread to upload files
                    var uploadFilesParam = new UploadFilesParam()
                    {
                        RequestParam = inputParam.RequestParam,
                        ProgressBar = inputParam.ProgressBar
                    };
                    Thread newThread = new Thread(AsyncUploadFiles);
                    newThread.Start(uploadFilesParam);
                }));
            }
            Log.Debug(methodName + "-");
        }

        private async void AsyncUploadFiles(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (UploadFilesParam)input;

            var hasNetworkIssue = false;
            //upload files
            string tempFolderPath =
                Path.Combine(Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\temp\uploads\"), inputParam.RequestParam.RequestCode);
            var zipFilePath = Path.Combine(tempFolderPath, inputParam.RequestParam.FileName);
            AsyncLoggerDebug(string.Format(" - zipFilePath: {0}", zipFilePath));
            var uploadLog = new List<string>();
            var uploadResult = false;
            var sessionValid = true;
            var chunkUpload = false;
            try
            {
                var uploadFile = await ApiHelper.UploadFileAsync(zipFilePath, inputParam.RequestParam.RequestId, Folder.Approver.ToString(), tempFolderPath);
                AsyncLoggerDebug(string.Format(" - uploadFile: {0}", JsonConvert.SerializeObject(uploadFile)));
                uploadLog = uploadFile.Item1;
                sessionValid = uploadFile.Item2;
                chunkUpload = uploadFile.Item3;
                if (sessionValid && chunkUpload)
                {
                    var uploadHash = await ApiHelper.UploadHashAsync(inputParam.RequestParam.RequestId, UtilsHelper.GetFileHash(zipFilePath),
                        Folder.Approver.ToString());
                    AsyncLoggerDebug(string.Format(" - uploadHash: {0}", JsonConvert.SerializeObject(uploadHash)));
                    uploadResult = uploadHash.Item1;
                    sessionValid = uploadHash.Item2;
                }
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }

            FileHelper.DeleteTempFolder(Path.Combine(tempFolderPath, "temp"));
            File.Delete(zipFilePath);
            FileHelper.DeleteTempFolder(tempFolderPath);

            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", sessionValid));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!chunkUpload)
            {
                AsyncLoggerInfo(string.Format(" - Msg: chunkUpload: {0}", chunkUpload));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.UploadChunkError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else if (!uploadResult)
            {
                AsyncLoggerInfo(string.Format(" - Msg: UploadResult: {0}", uploadResult));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.UploadHashError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", "Request has been submitted.", MessageBoxButton.OK);
                    _mainWindow.ReloadOrBackPage();
                    _mainWindow.CancelBlurBackground();
                }));
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncGetAsCert(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (VvipParam)input;
            //get AS public cert from AD
            var hasNetworkIssue = false;
            bool success;
            var asCert = "";
            var sessionValid = true;
            try
            {
                var getAsGeCert = await ApiHelper.GetAsGeCert();
                AsyncLoggerDebug(string.Format(" - getAsGeCert: {0}", JsonConvert.SerializeObject(getAsGeCert)));
                asCert = getAsGeCert.Item1;
                sessionValid = getAsGeCert.Item2;
                success = true;
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
                success = false;
            }
            if (string.IsNullOrEmpty(asCert))
            {
                AsyncLoggerInfo(" - Msg: Empty AS cert");
                success = false;
            }

            if (hasNetworkIssue)
            {
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!sessionValid)
            {
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!success)
            {
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.GetASCertError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    //new thread to sign and encrypt files with AS cert
                    inputParam.AsCert = asCert;
                    Thread newThread2 = new Thread(AsyncVvipSignEncryptFiles);
                    newThread2.Start(inputParam);
                }));
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncVvipSignEncryptFiles(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (VvipParam)input;
            var success = false;
            var exception = false;
            var errorMsg = "";
            try
            {
                var singEncryptResult = FileHelper.VvipSignEncryptFiles(inputParam.FileList, inputParam.ZipName,
                    inputParam.FolderPath, inputParam.AsCert, inputParam.UserPin, false, _metadata.MaxFileSize);
                AsyncLoggerDebug(string.Format(" - singEncryptResult: {0}", JsonConvert.SerializeObject(singEncryptResult)));
                success = singEncryptResult.Item1;
                errorMsg = singEncryptResult.Item2;
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    exception = true;
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.ASSignEncryptError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }

            if (!success)
            {
                AsyncLoggerInfo(string.Format(" - Msg: EncryptResult: {0}, Errormsg: {1}", success, errorMsg));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    if (!exception)
                    {
                        DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.ASSignEncryptError), MessageBoxButton.OK);
                    }
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                Thread newThread = new Thread(AsyncVvipUploadAsCopy);
                newThread.Start(inputParam);
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncVvipUploadAsCopy(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (VvipParam)input;

            var hasNetworkIssue = false;

            //copy files to local folder
            FileHelper.VvipMoveFilesToLocalFolder(inputParam.FileList, inputParam.RequestCode);

            //upload files
            string tempFolderPath =
                Path.Combine(Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\temp\uploads\"), inputParam.RequestCode);
            var zipFilePath = Path.Combine(tempFolderPath, inputParam.ZipName);
            AsyncLoggerDebug(string.Format(" - zipFilePath: {0}", zipFilePath));
            var uploadLog = new List<string>();
            var uploadResult = false;
            var sessionValid = true;
            var chunkUpload = false;
            try
            {
                var uploadFile = await ApiHelper.UploadFileAsync(zipFilePath, inputParam.RequestId, Folder.AS.ToString(), tempFolderPath);
                AsyncLoggerDebug(string.Format(" - uploadFile: {0}", JsonConvert.SerializeObject(uploadFile)));
                uploadLog = uploadFile.Item1;
                sessionValid = uploadFile.Item2;
                chunkUpload = uploadFile.Item3;
                if (sessionValid && chunkUpload)
                {
                    var uploadHash = await ApiHelper.UploadHashVvipAsync(inputParam.RequestId, UtilsHelper.GetFileHash(zipFilePath),
                        Folder.AS.ToString());
                    AsyncLoggerDebug(string.Format(" - uploadHash: {0}", JsonConvert.SerializeObject(uploadHash)));
                    uploadResult = uploadHash.Item1;
                    sessionValid = uploadHash.Item2;
                }
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }

            FileHelper.DeleteTempFolder(Path.Combine(tempFolderPath, "temp"));
            File.Delete(zipFilePath);

            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", sessionValid));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!chunkUpload)
            {
                AsyncLoggerInfo(string.Format(" - Msg: chunkUpload: {0}", chunkUpload));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.UploadChunkError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else if (!uploadResult)
            {
                AsyncLoggerInfo(string.Format(" - Msg: UploadResult: {0}", uploadResult));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.UploadHashError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                Thread newThread = new Thread(AsyncVvipUploadSigCopy);
                newThread.Start(inputParam);
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncVvipMoveFilesToLocalFolderAndUploadSigCopy(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (VvipParam)input;

            var hasNetworkIssue = false;

            string tempFolderPath =
                Path.Combine(Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\temp\uploads\"), inputParam.RequestCode);
            var sigZip = Path.Combine(tempFolderPath, inputParam.ZipName + "sig");
            var zipFilePath = Path.Combine(tempFolderPath, inputParam.ZipName);
            AsyncLoggerDebug(string.Format(" - zipFilePath: {0}", zipFilePath));

            //delete sign encrypt zip file
            FileHelper.DeleteTempFolder(Path.Combine(tempFolderPath, "temp"));
            File.Delete(zipFilePath);
            FileHelper.VvipMoveFilesToLocalFolder(inputParam.FileList, inputParam.RequestCode);

            File.Move(sigZip, zipFilePath);
            var uploadLog = new List<string>();
            var uploadResult = false;
            var sessionValid = true;
            var chunkUpload = false;
            try
            {
                //upload files to VVIP folder
                var uploadFile = await ApiHelper.UploadFileAsync(zipFilePath, inputParam.RequestId, Folder.VVIP.ToString(), tempFolderPath);
                AsyncLoggerDebug(string.Format(" - uploadFile: {0}", JsonConvert.SerializeObject(uploadFile)));
                uploadLog = uploadFile.Item1;
                sessionValid = uploadFile.Item2;
                chunkUpload = uploadFile.Item3;
                if (sessionValid && chunkUpload)
                {
                    var uploadHash = await ApiHelper.UploadHashVvipAsync(inputParam.RequestId, UtilsHelper.GetFileHash(zipFilePath),
                        Folder.VVIP.ToString());
                    AsyncLoggerDebug(string.Format(" - uploadHash: {0}", JsonConvert.SerializeObject(uploadHash)));
                    uploadResult = uploadHash.Item1;
                    sessionValid = uploadHash.Item2;
                }

                //upload to AS folder
                if (uploadResult && sessionValid)
                {
                    var uploadFileAS = await ApiHelper.UploadFileAsync(zipFilePath, inputParam.RequestId, Folder.AS.ToString(), tempFolderPath);
                    AsyncLoggerDebug(string.Format(" - uploadFileAS: {0}", JsonConvert.SerializeObject(uploadFileAS)));
                    uploadLog.AddRange(uploadFileAS.Item1);
                    sessionValid = uploadFileAS.Item2;
                    chunkUpload = uploadFileAS.Item3;

                    if (sessionValid && chunkUpload)
                    {
                        var uploadHash = await ApiHelper.UploadHashVvipAsync(inputParam.RequestId, UtilsHelper.GetFileHash(zipFilePath),
                            Folder.AS.ToString());
                        AsyncLoggerDebug(string.Format(" - uploadHashAS: {0}", JsonConvert.SerializeObject(uploadHash)));
                        uploadResult = uploadHash.Item1;
                        sessionValid = uploadHash.Item2;
                    }
                }
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }

            FileHelper.DeleteTempFolder(Path.Combine(tempFolderPath, "tempSig"));
            File.Delete(zipFilePath);
            FileHelper.DeleteTempFolder(tempFolderPath);

            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", sessionValid));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!chunkUpload)
            {
                AsyncLoggerInfo(string.Format(" - Msg: chunkUpload: {0}", chunkUpload));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.UploadChunkError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else if (!uploadResult)
            {
                AsyncLoggerInfo(string.Format(" - Msg: UploadResult: {0}", uploadResult));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.UploadHashError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                Thread newThread = new Thread(AsyncApproveRequest);
                newThread.Start(inputParam);
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncVvipUploadSigCopy(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (VvipParam)input;

            var hasNetworkIssue = false;
            //upload files
            string tempFolderPath =
                Path.Combine(Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\temp\uploads\"), inputParam.RequestCode);
            var sigZip = Path.Combine(tempFolderPath, inputParam.ZipName + "sig");
            var zipFilePath = Path.Combine(tempFolderPath, inputParam.ZipName);
            AsyncLoggerDebug(string.Format(" - zipFilePath: {0}", zipFilePath));
            File.Move(sigZip, zipFilePath);
            var uploadLog = new List<string>();
            var uploadResult = false;
            var sessionValid = true;
            var chunkUpload = false;
            try
            {
                var uploadFile = await ApiHelper.UploadFileAsync(zipFilePath, inputParam.RequestId, Folder.VVIP.ToString(), tempFolderPath);
                AsyncLoggerDebug(string.Format(" - uploadFile: {0}", JsonConvert.SerializeObject(uploadFile)));
                uploadLog = uploadFile.Item1;
                sessionValid = uploadFile.Item2;
                chunkUpload = uploadFile.Item3;
                if (sessionValid && chunkUpload)
                {
                    var uploadHash = await ApiHelper.UploadHashVvipAsync(inputParam.RequestId, UtilsHelper.GetFileHash(zipFilePath),
                        Folder.VVIP.ToString());
                    uploadResult = uploadHash.Item1;
                    sessionValid = uploadHash.Item2;
                }
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }

            FileHelper.DeleteTempFolder(Path.Combine(tempFolderPath, "tempSig"));
            File.Delete(zipFilePath);
            FileHelper.DeleteTempFolder(tempFolderPath);

            if (hasNetworkIssue)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!chunkUpload)
            {
                AsyncLoggerInfo(string.Format(" - Msg: chunkUpload: {0}", chunkUpload));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.UploadChunkError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else if (!uploadResult)
            {
                AsyncLoggerInfo(string.Format(" - Msg: UploadResult: {0}", uploadResult));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.UploadHashError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                Thread newThread = new Thread(AsyncApproveRequest);
                newThread.Start(inputParam);
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncApproveRequest(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (VvipParam)input;
            //approve request api
            var approveNetworkFails = false;
            var approveResult = false;
            var sessionValid = true;
            try
            {
                var approveRequest = await ApiHelper.ApproveRequestVvip(new Request
                {
                    RequestId = inputParam.RequestId,
                    Remarks = inputParam.Remark
                }, inputParam.UploadAsFile);
                AsyncLoggerDebug(string.Format(" - approveRequest: {0}", JsonConvert.SerializeObject(approveRequest)));
                approveResult = approveRequest.Item1;
                sessionValid = approveRequest.Item2;
            }
            catch (Exception exception)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                approveNetworkFails = true;
            }

            if (approveNetworkFails)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", approveNetworkFails));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!sessionValid)
            {
                AsyncLoggerInfo(string.Format(" - Msg: Session: {0}", sessionValid));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (approveResult)
            {
                AsyncLoggerInfo(string.Format(" - Msg: ApproveResult: {0}", approveResult));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", "Request has been submitted and approved.", MessageBoxButton.OK);
                    _mainWindow.ReloadOrBackPage();
                    _mainWindow.CancelBlurBackground();
                }));

            }
            else
            {
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.ApproveRequestError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            AsyncLoggerDebug("-");
        }

        private void AoBox_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter || e.Key == Key.Left || e.Key == Key.Down || e.Key == Key.Right || e.Key == Key.Up || e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl || e.Key == Key.LeftShift || e.Key == Key.RightShift)
                return;

            if (!AoDropdown.IsEditable)
                return;

            List<string> mylist = new List<string>();
            List<string> aoList = new List<string>();
            ObservableCollection<User> newAoList = new ObservableCollection<User>();
            foreach (User aoUser in OriginalAoUsers)
            {
                aoList.Add(aoUser.Name);
            }

            mylist = aoList.FindAll(delegate (string a)
            {
                return a.ToLower().Contains(AoDropdown.Text.ToLower().Trim());
            });
            if (string.IsNullOrEmpty(AoDropdown.Text))
            {
                if (Properties.Settings.Default.History != null)
                {
                    if (OriginalAoUsers.Any(user => user.Name == UserHistory[0].Name))
                    {
                        AoDropdown.ItemsSource = AoUsers;
                        return;
                    }
                    else
                    {
                        AoDropdown.ItemsSource = EmptyComboBoxItems;
                        return;
                    }
                }
                else
                {
                    AoDropdown.ItemsSource = EmptyComboBoxItems;
                    return;
                }
            }

            string s = AoDropdown.Text;
            AoDropdown.SelectedIndex = -1;
            AoDropdown.Text = s;

            foreach (string aoUser in mylist)
            {
                foreach (User u in OriginalAoUsers)
                {
                    if (u.Name == aoUser)
                    {
                        newAoList.Add(u);
                        break;
                    }
                }
            }

            if (mylist.Count == 0)
            {
                AoDropdown.ItemsSource = EmptyComboBoxItems;
            }
            else
            {
                AoDropdown.ItemsSource = newAoList;
            }
            AoDropdown.IsDropDownOpen = true;
        }

        private void AoDropDown_DropDownOpened(object sender, EventArgs e)
        {
            var textBox = Keyboard.FocusedElement as TextBox;
            if (textBox != null && textBox.Text.Length >= 1 && textBox.SelectionLength >= 1)
            {
                textBox.SelectionLength = 0;
                textBox.SelectionStart = textBox.Text.Length;
            }
        }

        private void HideValidationMessage()
        {
            AoValidationVisibility = Visibility.Hidden;
            ClassificationValidationVisibility = Visibility.Hidden;
            DestinationValidationVisibility = Visibility.Hidden;
            OtherDestinationValidationVisibility = Visibility.Hidden;
            PersonalDataValidationVisibility = Visibility.Hidden;
            PurposeValidationVisibility = Visibility.Hidden;
        }
        private void AoDropdown_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            AoDropdown.IsDropDownOpen = true;
        }

        private void ResetPage()
        {
            SessionData.Network = EnumHelper.GetNetwork(ConfigurationManager.AppSettings["networkid"]);
            IsUploadEnabled = false;
            IsDetailsEnabled = false;
            IsEmailFlowEnabled = false;
            _isFgFlowEnabled = false;

            FileObjects = new List<FileObject>();
            FilesView = new Files(_mainWindow, _main);
            FileFrameContent = FilesView;

            SubscribeToFilesViewButtonEvent();

            Purpose = "";
            Description = "";
            OtherDestination = "";
            OtherDestinationTextBoxVisibility = Visibility.Hidden;

            AoDropdown.IsEditable = SessionData.AppSettingData.AODropdown == 0 ? true : false;
            AoDropdownStyle = SessionData.AppSettingData.AODropdown == 0 ? (Style)FindResource("ComboBoxEditStyle") : (Style)FindResource("ComboBoxStyle");
            PlaceholderStyle = SessionData.AppSettingData.AODropdown == 0 ? (Style)FindResource("PlaceholderEnabledStyle") : (Style)FindResource("PlaceholderDisabledStyle");
            ApproverVisibility = _user.VvipLevel == 1 ? Visibility.Hidden : Visibility.Visible;
            NotifyVisibility = _user.VvipLevel == 1 ? Visibility.Visible : Visibility.Hidden;
            MagnifyingGlassVisibility = ((ApproverVisibility == Visibility.Visible) && (SessionData.AppSettingData.AODropdown == 0)) ? Visibility.Visible : Visibility.Hidden;

            AoAboveSearchBarVisibility = Visibility.Hidden;
            NoAboveSearchBarVisibility = Visibility.Hidden;
            if (SessionData.AppSettingData.AODropdown == 0 && _user.VvipLevel < 2)
            {
                AoAboveSearchBarVisibility = _user.VvipLevel == 1 ? Visibility.Hidden : Visibility.Visible;
                NoAboveSearchBarVisibility = _user.VvipLevel == 1 ? Visibility.Visible : Visibility.Hidden;
            }

            if (_user.VvipLevel == 2)
            {
                VvipAo = "Not Applicable";
                AoDropdownVisibility = Visibility.Hidden;
                VvipAoVisibility = Visibility.Visible;
                PlaceholderStyle = (Style)FindResource("PlaceholderDisabledStyle");
                MagnifyingGlassVisibility = Visibility.Hidden;
            }
            else
            {
                VvipAo = "";
                AoDropdownVisibility = Visibility.Visible;
                VvipAoVisibility = Visibility.Hidden;
            }

            AoDropdown.SelectedIndex = -1;
            ClassificationDropDown.Text = "";
            DestinationDropDown.Text = _dropdownDefaultText;
            PersonalDataDropDown.Text = _dropdownDefaultText;

            HideValidationMessage();
            Destinations = GetDestinationBasedOnClassification();
        }

        #endregion PrivateMethods

        #region BindingProperties

        private IEnumerable<string> _classifications;

        public IEnumerable<string> Classifications
        {
            get { return _classifications; }
            set
            {
                _classifications = value;
                OnPropertyChanged("Classifications");
            }
        }

        private string _selectedClassification;

        public string SelectedClassification
        {
            get { return _selectedClassification; }
            set
            {
                _selectedClassification = value;
                OnPropertyChanged("SelectedClassification");
            }
        }

        private IEnumerable<string> _destinations;

        public IEnumerable<string> Destinations
        {
            get { return _destinations; }
            set
            {
                _destinations = value;
                OnPropertyChanged("Destinations");
            }
        }

        private string _selectedDestination;

        public string SelectedDestination
        {
            get { return _selectedDestination; }
            set
            {
                _selectedDestination = value;
                OnPropertyChanged("SelectedDestination");
            }
        }

        private Page _fileFrameContent;

        public Page FileFrameContent
        {
            get { return _fileFrameContent; }
            set
            {
                _fileFrameContent = value;
                OnPropertyChanged("FileFrameContent");
            }
        }

        private Visibility _otherDestinationTextBoxVisibility;

        public Visibility OtherDestinationTextBoxVisibility
        {
            get { return _otherDestinationTextBoxVisibility; }
            set
            {
                _otherDestinationTextBoxVisibility = value;
                OnPropertyChanged("OtherDestinationTextBoxVisibility");
            }
        }

        private string _otherDestination;

        public string OtherDestination
        {
            get { return _otherDestination; }
            set
            {
                _otherDestination = value;
                OnPropertyChanged("OtherDestination");
            }
        }

        private string _purpose;

        public string Purpose
        {
            get { return _purpose; }
            set
            {
                _purpose = value;
                OnPropertyChanged("Purpose");
            }
        }

        private string _description;

        public string Description
        {
            get { return _description; }
            set
            {
                _description = value;
                OnPropertyChanged("Description");
            }
        }

        private ObservableCollection<User> _aoUsers;

        public ObservableCollection<User> AoUsers
        {
            get { return _aoUsers; }
            set
            {
                _aoUsers = value;
                OnPropertyChanged("AoUsers");
            }
        }

        private User _selectedAo;

        public User SelectedAo
        {
            get { return _selectedAo; }
            set
            {
                _selectedAo = value;
                OnPropertyChanged("SelectedAo");
            }
        }

        private IEnumerable<string> _sensitivities;

        public IEnumerable<string> Sensitivities
        {
            get { return _sensitivities; }
            set
            {
                _sensitivities = value;
                OnPropertyChanged("Sensitivities");
            }
        }

        private string _selectedSensitivity;

        public string SelectedSensitivity
        {
            get { return _selectedSensitivity; }
            set
            {
                _selectedSensitivity = value;
                OnPropertyChanged("SelectedSensitivity");
            }
        }

        private Visibility _aoValidationVisibility;

        public Visibility AoValidationVisibility
        {
            get { return _aoValidationVisibility; }
            set
            {
                _aoValidationVisibility = value;
                OnPropertyChanged("AoValidationVisibility");
            }
        }

        private Visibility _classificationValidationVisibility;

        public Visibility ClassificationValidationVisibility
        {
            get { return _classificationValidationVisibility; }
            set
            {
                _classificationValidationVisibility = value;
                OnPropertyChanged("ClassificationValidationVisibility");
            }
        }

        private Visibility _destinationValidationVisibility;

        public Visibility DestinationValidationVisibility
        {
            get { return _destinationValidationVisibility; }
            set
            {
                _destinationValidationVisibility = value;
                OnPropertyChanged("DestinationValidationVisibility");
            }
        }

        private Visibility _otherDestinationValidationVisibility;

        public Visibility OtherDestinationValidationVisibility
        {
            get { return _otherDestinationValidationVisibility; }
            set
            {
                _otherDestinationValidationVisibility = value;
                OnPropertyChanged("OtherDestinationValidationVisibility");
            }
        }

        private Visibility _personalDataValidationVisibility;

        public Visibility PersonalDataValidationVisibility
        {
            get { return _personalDataValidationVisibility; }
            set
            {
                _personalDataValidationVisibility = value;
                OnPropertyChanged("PersonalDataValidationVisibility");
            }
        }

        private Visibility _purposeValidationVisibility;

        public Visibility PurposeValidationVisibility
        {
            get { return _purposeValidationVisibility; }
            set
            {
                _purposeValidationVisibility = value;
                OnPropertyChanged("PurposeValidationVisibility");
            }
        }

        private string _classFieldName;

        public string ClassFieldName
        {
            get { return _classFieldName; }
            set
            {
                _classFieldName = value + ":";
                OnPropertyChanged("ClassFieldName");
            }
        }

        private string _desFieldName;

        public string DesFieldName
        {
            get { return _desFieldName; }
            set
            {
                _desFieldName = value + ":";
                OnPropertyChanged("DesFieldName");
            }
        }

        private string _senFieldName;

        public string SenFieldName
        {
            get { return _senFieldName; }
            set
            {
                _senFieldName = value + ":";
                OnPropertyChanged("SenFieldName");
            }
        }

        private string _vvipAo;

        public string VvipAo
        {
            get { return _vvipAo; }
            set
            {
                _vvipAo = value;
                OnPropertyChanged("VvipAo");
            }
        }

        private Visibility _vvipAoVisibility;

        public Visibility VvipAoVisibility
        {
            get { return _vvipAoVisibility; }
            set
            {
                _vvipAoVisibility = value;
                OnPropertyChanged("VvipAoVisibility");
            }
        }

        private Visibility _aoDropdownVisibility;

        public Visibility AoDropdownVisibility
        {
            get { return _aoDropdownVisibility; }
            set
            {
                _aoDropdownVisibility = value;
                OnPropertyChanged("AoDropdownVisibility");
            }
        }

        private Style _AoDropdownStyle;
        public Style AoDropdownStyle
        {
            get { return _AoDropdownStyle; }
            set
            {
                _AoDropdownStyle = value;
                OnPropertyChanged("AoDropdownStyle");
            }
        }

        private Style _PlaceholderStyle;
        public Style PlaceholderStyle
        {
            get { return _PlaceholderStyle; }
            set
            {
                _PlaceholderStyle = value;
                OnPropertyChanged("PlaceholderStyle");
            }
        }

        private bool _editText;

        public bool EditText
        {
            get { return _editText; }
            set
            {
                _editText = value;
                OnPropertyChanged("EditText");
            }
        }

        private Visibility _approverVisibility;

        public Visibility ApproverVisibility
        {
            get { return _approverVisibility; }
            set
            {
                _approverVisibility = value;
                OnPropertyChanged("ApproverVisibility");
            }
        }

        private Visibility _notifyVisibility;

        public Visibility NotifyVisibility
        {
            get { return _notifyVisibility; }
            set
            {
                _notifyVisibility = value;
                OnPropertyChanged("NotifyVisibility");
            }
        }

        private Visibility _magnifyingGlassVisibility;

        public Visibility MagnifyingGlassVisibility
        {
            get { return _magnifyingGlassVisibility; }
            set
            {
                _magnifyingGlassVisibility = value;
                OnPropertyChanged("MagnifyingGlassVisibility");
            }
        }

        private Visibility _aoAboveSearchBarVisibility;

        public Visibility AoAboveSearchBarVisibility
        {
            get { return _aoAboveSearchBarVisibility; }
            set
            {
                _aoAboveSearchBarVisibility = value;
                OnPropertyChanged("AoAboveSearchBarVisibility");
            }
        }

        private Visibility _noAboveSearchBarVisibility;

        public Visibility NoAboveSearchBarVisibility
        {
            get { return _noAboveSearchBarVisibility; }
            set
            {
                _noAboveSearchBarVisibility = value;
                OnPropertyChanged("NoAboveSearchBarVisibility");
            }
        }

        private void FgRadioButton_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
            ResetPage();
            IsUploadEnabled = true;
            IsEmailFlowEnabled = false;
            IsFgFlowEnabled = true;
            Destinations = GetDestinationBasedOnClassification();
        }

        private void EmailRadioButton_Click(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
            ResetPage();
            IsUploadEnabled = true;
            IsEmailFlowEnabled = true;
            IsFgFlowEnabled = false;
            Destinations = GetDestinationBasedOnClassification();
        }

        #endregion BindingProperties
    }
}
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using KIPFileDecryption.Interface;
using KIPFileDecryption.Models;
using KIPFileDecryption.ViewModel;
using Library;
using Library.Models;
using log4net;
using Microsoft.WindowsAPICodePack.Dialogs;
using Newtonsoft.Json;
using FileModel = KIPFileDecryption.ViewModel.FileModel;
using RequestModel = KIPFileDecryption.ViewModel.RequestModel;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for RequestDetail.xaml
    /// </summary>
    public partial class RequestDetail : Page, INotifyPropertyChanged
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
        public RequestDetail(RequestDetailInput input)
        {
            InitializeComponent();

            _mainWindow = input.MainWindow;
            _main = input.Main;
            DataContext = this;
            _user = SessionData.User;
            _role = input.Role;
            _requestId = input.RequestId;
            _isFromRoApproved = input.IsFromRoApproved;
            _manualPinInput = Convert.ToBoolean(ConfigurationManager.AppSettings["ManualPinInput"]);
            

            ApproveRejectButtonVisibility = input.IsEditable ? Visibility.Visible : Visibility.Hidden;
            NewInterfaceVisible = input.IsNewAOUI ? Visibility.Visible : Visibility.Hidden;
            OldInterfaceVisible = input.IsOldAOUI ? Visibility.Visible : Visibility.Hidden;
            BackButtonVisibility = input.IsNewROUI && input.IsDownloadable ? Visibility.Hidden : Visibility.Visible;
            NewApprovedInterfaceVisible = input.IsNewROUI && input.IsDownloadable ? Visibility.Visible : Visibility.Hidden;
            DownloadButtonVisibility = input.IsDownloadable ? Visibility.Visible : Visibility.Hidden;
            DownloadButtonText = input.IsFromRoApproved ? "DECRYPT FILES" : "DOWNLOAD FILES";
            CancelButtonVisibility = input.IsFromRoPending ? Visibility.Visible : Visibility.Hidden;
            AoApprovedEmailDestination = input.IsEmailFlow ? Visibility.Visible : Visibility.Hidden;
            AoApprovedFgDestination = input.IsEmailFlow ? Visibility.Hidden : Visibility.Visible;
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private readonly User _user;
        private readonly Role _role;
        private readonly IMainWindow _mainWindow;
        private MainWindow _main;
        private readonly int _requestId;
        private ClientRequest _clientRequest;
        private List<MetaData> _metaDatas;
        private CDMappingNames _cDMappingNames;
        private bool _manualPinInput;

        public event PropertyChangedEventHandler PropertyChanged;

        private readonly string _downloadTempFolder =
            Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\temp\downloads");

        private readonly string _reuploadTempFolder =
            Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\temp\reuploads");

        private readonly string _downloadFolder = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\Downloads");
        private readonly bool _isFromRoApproved;

        private readonly string _aoDeclareText =
            "I have reviewed the file content and confirmed that the decryption is necessary for the intended work purpose, and that it complies with MINDEF/SAF file decryption policy.";

        private readonly string _roDeclareText =
            "I shall ensure that the decrypted file(s) are transferred via authorised Flash Guard to the approved system/network of equivalent or higher security classification. I shall also ensure that the file(s) are securely erased from the Flash Guard immediately after the transfer.";

        #endregion Properties

        #region EventMethods

        private async void RequestDetail_OnLoaded(object sender, RoutedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
            progressBar.Show();

            var hasNetworkIssue = false;
            var sessionValid = true;
            _clientRequest = new ClientRequest();
            _metaDatas = new List<MetaData>();
            try
            {
                var getRequest = await ApiHelper.GetRequestByRequestId(_requestId);
                AsyncLoggerDebug(string.Format(" - getRequest: {0}", JsonConvert.SerializeObject(getRequest)));
                _clientRequest = getRequest.Item1;
                sessionValid = getRequest.Item2;
                if (sessionValid)
                {
                    var getMetadata = await ApiHelper.GetFileMetadataAsync(_requestId);
                    AsyncLoggerDebug(string.Format(" - getMetadata: {0}", JsonConvert.SerializeObject(getMetadata)));
                    _metaDatas = getMetadata.Item1;
                    sessionValid = getMetadata.Item2;
                    if (sessionValid)
                    {
                        var getCdMappingNames = await ApiHelper.GetCdmappingNames();
                        AsyncLoggerDebug(string.Format(" - getCdMappingNames: {0}", JsonConvert.SerializeObject(getCdMappingNames)));
                        _cDMappingNames = getCdMappingNames.Item1;
                        sessionValid = getCdMappingNames.Item2;
                    }
                }
            }
            catch (Exception exception)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                hasNetworkIssue = true;
            }

            Request = _clientRequest.ConvertToViewModel();
            Files = _metaDatas.ConvertToFileModels();
            InHouseAppButtonsVisibility = GetInHouseAppButtonVisibility();
            RemarkVisibility = (_clientRequest.Status == Status.Approved || _clientRequest.Status == Status.Rejected) && !string.IsNullOrEmpty(_clientRequest.Remark)
                ? Visibility.Visible
                : Visibility.Hidden;
            ClassFieldName = _cDMappingNames.ClassName;
            DesFieldName = _cDMappingNames.DesName;
            SenFieldName = _cDMappingNames.SenName;
            SetRequesterApproverVisibility();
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

        private void DownloadFilesButton_OnClick(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");

            _mainWindow.BlurBackground();

            if (_isFromRoApproved)
            {
                var declareResult = Declaration.Show(_main, _roDeclareText);
                if (declareResult == MessageBoxResult.Yes)
                {
                    var apiBase = ConfigHelper.GetString("ApiBase");
                    var inHouseAppHelper = new InHouseAppHelper(apiBase);
                    Log.Debug(string.Format(" - inHouseAppHelper: {0}", JsonConvert.SerializeObject(inHouseAppHelper)));
                    inHouseAppHelper.CleanStoreReceiveFolder();
                    var hasNoJobFile = inHouseAppHelper.CheckSendFolderEmpty();
                    Log.Debug(string.Format(" - hasNoJobFile: {0}", hasNoJobFile));
                    if (!hasNoJobFile)
                    {
                        DrwsMessageBox.Show(_main, "", "Another file decryption task is currently running. Please try again later.", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    var dialog = new CommonOpenFileDialog
                    {
                        InitialDirectory = _downloadFolder,
                        IsFolderPicker = true
                    };
                    if (dialog.ShowDialog() == CommonFileDialogResult.Ok)
                    {
                        var checkFolderRemovable = PageHelper.CheckFolderRemovable(dialog.FileName);
                        if (checkFolderRemovable)
                        {
                            if (!PageHelper.IsDirectoryWritable(dialog.FileName)){
                                DrwsRichTextMessageBox.FlashGuardWriteError(_main);
                                inHouseAppHelper.CleanStoreReceiveFolder();
                                _mainWindow.CancelBlurBackground();
                                return;
                            }

                            string PNPDeviceID = PageHelper.GetPNPDeviceID(dialog.FileName);
                            //detecting smart card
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
                                    var msgBoxResult = DrwsMessageBox.Show(_main, "", smartCardDetectedResult.Item2, MessageBoxButton.YesNo);
                                    if (msgBoxResult == MessageBoxResult.No)
                                    {
                                        _mainWindow.CancelBlurBackground();
                                        return;
                                    }
                                }
                            }
                            Log.Debug(string.Format(" - VvipLevel: {0}", _clientRequest.VvipLevel));
                            if (_clientRequest.VvipLevel == 0)
                            {
                                //normal user
                                var cardPin = "";
                                if (_manualPinInput)
                                {
                                    //user pin input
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

                                //put files in store folder
                                var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                                progressBar.Show();

                                //new thread to download file chunks
                                var inHouseAppParam = new InHouseAppParam()
                                {
                                    InHouseAppHelper = inHouseAppHelper,
                                    Role = Role.Requester,
                                    RequestId = _clientRequest.Id,
                                    FileName = _clientRequest.FileName,
                                    Token = SessionData.Token.access_token,
                                    UserPin = cardPin,
                                    SessionKey = SessionData.SessionKey,
                                    ProgressBar = progressBar,
                                    Destination = dialog.FileName,
                                    RequestCode = _clientRequest.RequestCode,
                                    VvipLevel = _clientRequest.VvipLevel,
                                    PNPDeviceID = PNPDeviceID

                                };
                                Thread newThread = new Thread(AsyncPutFilesInStoreFolder);
                                newThread.Start(inHouseAppParam);
                            }
                            else
                            {
                                //vvip user
                                var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                                progressBar.Show();

                                //new thread to put files from local to store folder
                                var inHouseAppParam = new InHouseAppParam()
                                {
                                    InHouseAppHelper = inHouseAppHelper,
                                    Role = Role.Requester,
                                    RequestId = _clientRequest.Id,
                                    FileName = _clientRequest.FileName,
                                    Token = SessionData.Token.access_token,
                                    SessionKey = SessionData.SessionKey,
                                    ProgressBar = progressBar,
                                    Destination = dialog.FileName,
                                    RequestCode = _clientRequest.RequestCode,
                                    VvipLevel = _clientRequest.VvipLevel,
                                    PNPDeviceID = PNPDeviceID
                                };
                                Thread newThread = new Thread(AsyncPutFilesInStoreFolder);
                                newThread.Start(inHouseAppParam);
                            }
                        }
                        else
                        {
                            DrwsMessageBox.Show(_main, "", "Please save the file(s) on a White KIP Flash Guard", MessageBoxButton.OK);
                            inHouseAppHelper.CleanStoreReceiveFolder();
                            _mainWindow.CancelBlurBackground();
                            return;
                        }
                    }
                    
                    else
                    {
                        _mainWindow.CancelBlurBackground();
                        return;
                    }
                }
                else
                {
                    _mainWindow.CancelBlurBackground();
                    return;
                }
            }
            else
            {
                var dialog = new CommonOpenFileDialog
                {
                    InitialDirectory = _downloadFolder,
                    IsFolderPicker = true
                };
                if (dialog.ShowDialog() == CommonFileDialogResult.Ok)
                {
                    //detecting smart card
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
                            var msgBoxResult = DrwsMessageBox.Show(_main, "", smartCardDetectedResult.Item2, MessageBoxButton.YesNo);
                            if (msgBoxResult == MessageBoxResult.No)
                            {
                                _mainWindow.CancelBlurBackground();
                                return;
                            }
                        }
                    }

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

                    var selectedFolder = dialog.FileName;

                    //new thread to download file chunks
                    string tempFolderPath = Path.Combine(_downloadTempFolder, _clientRequest.RequestCode);
                    FileHelper.CreateTempFolder(tempFolderPath);
                    var downloadFilesParam = new DownloadFilesParam()
                    {
                        UserPin = cardPin,
                        SelectedFolder = selectedFolder,
                        TempFolderPath = tempFolderPath,
                        ProgressBar = progressBar
                    };
                    Thread newThread = new Thread(AsyncDownloadFileChunks);
                    newThread.Start(downloadFilesParam);
                }
                else
                {
                    _mainWindow.CancelBlurBackground();
                    return;
                }
            }
            Log.Debug(methodName + "-");
        }

        private void FileList_OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        private void ArrowButton_OnClick(object sender, RoutedEventArgs e)
        {
            SessionData.ResetSessionTimer();

            _mainWindow.ReloadOrBackPage();
        }

        private void ApproveButton_OnClick(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();

            var declareResult = Declaration.Show(_main, _aoDeclareText);
            if (declareResult == MessageBoxResult.Yes)
            {
                //detecting smart card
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
                        var msgBoxResult = DrwsMessageBox.Show(_main, "", smartCardDetectedResult.Item2, MessageBoxButton.YesNo);
                        if (msgBoxResult == MessageBoxResult.No)
                        {
                            _mainWindow.CancelBlurBackground();
                            return;
                        }
                    }
                }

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

                //remark input
                var result = new ApproveDialog("Add comments (optional)", _main).Show();
                if (result.Item1 == MessageBoxResult.OK)
                {
                    var progressBarDecrypting = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                    progressBarDecrypting.Show();

                    //new thread to download file chunks
                    string tempFolderPath = Path.Combine(_downloadTempFolder, _clientRequest.RequestCode);
                    Log.Debug(string.Format(" - tempFolderPath: {0}", tempFolderPath));
                    FileHelper.CreateTempFolder(tempFolderPath);
                    var downloadFilesParam = new DownloadFilesParam()
                    {
                        UserPin = cardPin,
                        SelectedFolder = "",
                        TempFolderPath = tempFolderPath,
                        ProgressBar = progressBarDecrypting,
                        Remark = result.Item2
                    };
                    Thread newThread = new Thread(AsyncDownloadFileChunks);
                    newThread.Start(downloadFilesParam);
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
            Log.Debug(methodName + "-");
        }

        private async void RejectButton_OnClick(object sender, RoutedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();

            var result = new ApproveDialog("Add comments (optional)", _main).Show();
            if (result.Item1 == MessageBoxResult.OK)
            {
                var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                progressBar.Show();

                //reject request api
                var rejectNetworkFails = false;
                var rejectResult = false;
                var sessionValid = true;
                try
                {
                    var rejectRequest = await ApiHelper.RejectRequest(new Request
                    {
                        RequestId = _requestId,
                        Remarks = result.Item2
                    });
                    AsyncLoggerDebug(string.Format(" - rejectRequest: {0}", JsonConvert.SerializeObject(rejectRequest)));
                    rejectResult = rejectRequest.Item1;
                    sessionValid = rejectRequest.Item2;
                }
                catch (Exception exception)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                    rejectNetworkFails = true;
                }
                if (rejectNetworkFails)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", rejectNetworkFails));
                    progressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                    return;
                }
                if (!sessionValid)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                    progressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                    return;
                }

                progressBar.Close();
                if (rejectResult)
                {    
                    DrwsMessageBox.Show(_main, "", "Request has been rejected.", MessageBoxButton.OK);
                    _mainWindow.ReloadOrBackPage();
                }
                else
                {
                    AsyncLoggerInfo(string.Format(" - Msg: rejectResult: {0}", rejectResult));
                    DrwsMessageBox.Show(_main, "", "Error rejecting request. Your request will not be rejected. Please try again later. If problem persists, please contact SMC support.", MessageBoxButton.OK);
                }
            }
            AsyncLoggerDebug("-");
            _mainWindow.CancelBlurBackground();
        }

        private async void CancelButton_OnClick(object sender, RoutedEventArgs e)
        {
            AsyncLoggerDebug("+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();
            var result = DrwsMessageBox.Show(_main, "", "Do you want to cancel the request?",
                MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes)
            {
                var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                progressBar.Show();

                //cancel request api
                var cancelNetworkFails = false;
                var cancelResult = false;
                var sessionValid = true;
                try
                {
                    var cancelRequest = await ApiHelper.CancelRequest(_requestId);
                    AsyncLoggerDebug(string.Format(" - cancelRequest: {0}", cancelRequest));
                    cancelResult = cancelRequest.Item1;
                    sessionValid = cancelRequest.Item2;
                }
                catch (Exception exception)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", exception.Message));
                    cancelNetworkFails = true;
                }
                if (cancelNetworkFails)
                {
                    progressBar.Close();
                    AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", cancelNetworkFails));
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                    reconnectionMessageBox.Show();
                    return;
                }

                if (!sessionValid)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                    progressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                    return;
                }

                progressBar.Close();
                if (cancelResult)
                {
                    DrwsMessageBox.Show(_main, "", "Request has been cancelled.", MessageBoxButton.OK);
                    _mainWindow.ReloadOrBackPage();
                }
                else
                {
                    AsyncLoggerInfo(string.Format(" - Msg: cancelResult: {0}", cancelResult));
                    DrwsMessageBox.Show(_main, "", "Error canceling request. Your request will not be canceled. Please try again later. If problem persists, please contact SMC support.", MessageBoxButton.OK);
                }
            }
            AsyncLoggerDebug("-");
            _mainWindow.CancelBlurBackground();
        }

        #endregion EventMethods

        #region PrivateMethods

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private Visibility GetInHouseAppButtonVisibility()
        {
            if (_clientRequest.Status == Status.Approved && SessionData.User.IsRequester)
            {
                return Visibility.Visible;
            }

            return Visibility.Hidden;
        }

        private void SetRequesterApproverVisibility()
        {
            RequesterVisibility = ApproverVisibility = VvipSlashVisibility = VvipRoVisibility = VvipAoVisibility = NotifyVisibility = Visibility.Collapsed;
            NOHeight = "0";
            if (_clientRequest.VvipLevel == 0)
            {
                if (_role == Role.Requester)
                {
                    ApproverVisibility = Visibility.Visible;
                }
                else
                {
                    RequesterVisibility = Visibility.Visible;
                }
            }
            else if(_clientRequest.VvipLevel == 1)
            {
                NOHeight = "*";
                if (_role == Role.Requester)
                {
                    VvipAoVisibility = Visibility.Visible;
                    VvipSlashVisibility = Visibility.Visible;
                    NotifyVisibility = Visibility.Visible;
                    
                }
                else
                {
                    VvipRoVisibility = Visibility.Visible;
                    VvipSlashVisibility = Visibility.Visible;
                    NotifyVisibility = Visibility.Visible;
                }
            }
            else
            {
                if (_role == Role.Requester)
                {
                    VvipAoVisibility = Visibility.Visible;
                    VvipSlashVisibility = Visibility.Visible;
                }
                else
                {
                    VvipRoVisibility = Visibility.Visible;
                    VvipSlashVisibility = Visibility.Visible;
                }
            }
        }

        private async void AsyncDownloadFileChunks(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (DownloadFilesParam) input;

            //download files chunks and merge files
            var hasNetworkIssue1 = false;
            var downloadSuccess = false;
            var fileHash = new FileHash();
            var sessionValid = true;
            var fileExist = true;
            try
            {
                var downloadFileResult = await ApiHelper.DownloadFileAsync(_requestId, _role.ToString(),"Not thumbdrive");
                AsyncLoggerDebug(string.Format(" - downloadFileResult: {0}", JsonConvert.SerializeObject(downloadFileResult)));
                downloadSuccess = downloadFileResult.Item1;
                fileHash = downloadFileResult.Item2;
                sessionValid = downloadFileResult.Item3;
                fileExist = downloadFileResult.Item4;
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue1 = true;
            }

            if (hasNetworkIssue1)
            {
                AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}", hasNetworkIssue1));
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
            else if (!fileExist)
            {
                AsyncLoggerInfo(string.Format(" - Msg: File exist: {0}", fileExist));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.FileNotExist), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else if (!downloadSuccess)
            {
                AsyncLoggerInfo(string.Format(" - Msg: DownloadSuccess: {0}", downloadSuccess));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.DownloadFileError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                string tempFolderPath = Path.Combine(_downloadTempFolder, _clientRequest.RequestCode);
                FileHelper.CreateTempFolder(tempFolderPath);

                //download chunk
                var hasNetworkIssue2 = false;
                var fileParts = new List<string>();
                var sessionValidChunk = true;
                try
                {
                    var downloadChunk = await ApiHelper.DownloadChunk(fileHash.fileChunks, tempFolderPath);
                    fileParts = downloadChunk.Item1;
                    sessionValidChunk = downloadChunk.Item2;
                }
                catch (Exception e)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                    hasNetworkIssue2 = true;
                    FileHelper.DeleteTempFolder(tempFolderPath);
                }

                if (hasNetworkIssue2)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: NetworkIssue: {0}, Download: {1}", hasNetworkIssue2, downloadSuccess));
                    await Dispatcher.BeginInvoke(new Action(() =>
                    {
                        inputParam.ProgressBar.Close();
                        var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                        reconnectionMessageBox.Show();
                    }));
                }
                else if (!sessionValidChunk)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: SessionValidChunk: {0}", sessionValidChunk));
                    await Dispatcher.BeginInvoke(new Action(() =>
                    {
                        inputParam.ProgressBar.Close();
                        var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                        reconnectionMessageBox.Show();
                    }));
                }
                else
                {
                    var mergeResult = FileHelper.MergeFiles(fileParts, fileHash.hash);
                    AsyncLoggerDebug(string.Format(" - mergeResult: {0}", mergeResult));
                    var filePath = Path.Combine(tempFolderPath, _clientRequest.FileName);
                    AsyncLoggerDebug(string.Format(" - filePath: {0}", filePath));
                    await Dispatcher.BeginInvoke(new Action(() =>
                     {
                        //new thread to decrypt files
                        var decryptParam = new DecryptParam
                         {
                             TempFolderPath = tempFolderPath,
                             ZipFilePath = filePath,
                             UserPin = inputParam.UserPin,
                             MergeResult = mergeResult,
                             SelectedFolder = inputParam.SelectedFolder,
                             ProgressBar = inputParam.ProgressBar,
                             Remark = inputParam.Remark
                         };
                         Thread newThread = new Thread(AsyncDecryptFiles);
                         newThread.Start(decryptParam);
                     }));
                }
            }
            AsyncLoggerDebug("-");
        }

        private void AsyncDecryptFiles(object input)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            var inputParam = (DecryptParam)input;
            var success = false;
            bool exception = false;
            string errorMessage = "";
            try
            {
                var decryptResult = FileHelper.DecryptFiles(inputParam.TempFolderPath, inputParam.ZipFilePath, inputParam.UserPin, _manualPinInput);
                AsyncLoggerDebug(string.Format(" - decryptResult: {0}", decryptResult));
                success = decryptResult.Item1;
                errorMessage = decryptResult.Item2;
            }
            catch (Exception e)
            {
                Log.Error($"{methodName}: { e.Message} ");
                exception = true;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.DecryptFileError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }

            if (!success)
            {
                Log.Info($"{methodName}: DecryptResult: {success} ");
                if (!exception)
                {
                    if (errorMessage == "Method C_Decrypt returned CKR_ENCRYPTED_DATA_INVALID")
                    {
                        AsyncLoggerInfo(string.Format(" - Msg: AsyncDecryptFiles: {0}", string.IsNullOrEmpty(errorMessage)));
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            inputParam.ProgressBar.Close();
                            DrwsRichTextMessageBox.InvalidCertError(_main);
                            _mainWindow.CancelBlurBackground();
                        }));
                    }
                    else {
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            inputParam.ProgressBar.Close();
                            DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.DecryptFileError), MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                        }));
                    }
                }
            }
            else
            {
                try
                { 
                    bool integrityCheck;
                    if (inputParam.SelectedFolder != "")
                    {
                        var destinationFolder = Path.Combine(inputParam.SelectedFolder, _clientRequest.RequestCode);
                        FileHelper.CopyFilesToSelectedFolder(destinationFolder,
                            Path.Combine(inputParam.TempFolderPath, "unzip"));
                        integrityCheck = FileHelper.CheckFilesIntegrity(destinationFolder, _metaDatas);
                        AsyncLoggerDebug(string.Format(" - integrityCheck: {0}", integrityCheck));
                        FileHelper.DeleteTempFolder(inputParam.TempFolderPath);
                    }
                    else
                    {
                        integrityCheck = FileHelper.CheckFilesIntegrity(Path.Combine(inputParam.TempFolderPath, "unzip"), _metaDatas);
                        AsyncLoggerDebug(string.Format(" - integrityCheck: {0}", integrityCheck));
                        FileHelper.DeleteTempFolder(Path.Combine(inputParam.TempFolderPath, "temp"));
                        File.Delete(inputParam.ZipFilePath);
                    }

                    if (inputParam.MergeResult && integrityCheck)
                    {
                        if (inputParam.SelectedFolder != "")
                        {
                            Dispatcher.BeginInvoke(new Action(() =>
                            {
                                inputParam.ProgressBar.Close();
                                DrwsMessageBox.Show(_main, "", "File(s) has been successfully downloaded.", MessageBoxButton.OK);
                                _mainWindow.CancelBlurBackground();
                            }));
                        }
                        else
                        {
                            Dispatcher.BeginInvoke(new Action(() =>
                            {
                                string tempUploadFolder = Path.Combine(_reuploadTempFolder, _clientRequest.RequestCode);
                                FileHelper.CreateTempFolder(tempUploadFolder);

                                //new thread to re-upload files
                                var reUploadFilesParam = new ReUploadFilesParam()
                                {
                                    FileName = _clientRequest.FileName,
                                    RequestId = _requestId,
                                    UserPin = inputParam.UserPin,
                                    TempFolderPath = tempUploadFolder,
                                    ProgressBar = inputParam.ProgressBar,
                                    Remark = inputParam.Remark,
                                    Encryption = _clientRequest.Encryption
                                };
                                Thread newThread = new Thread(AsyncGetRoGeCert);
                                newThread.Start(reUploadFilesParam);
                            }));
                        }
                    }
                    else
                    {
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            Log.Info($"{new StackTrace().GetFrame(0).GetMethod().Name}: MergeResult: {inputParam.MergeResult} integrityCheck: {integrityCheck}");
                            inputParam.ProgressBar.Close();
                            DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.FileIntegrityError), MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                        }));
                    }
                }
                catch (Exception e)
                {
                    Log.Info($"{new StackTrace().GetFrame(0).GetMethod().Name}: {e.Message}");
                    FileHelper.DeleteTempFolder(inputParam.TempFolderPath);
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        inputParam.ProgressBar.Close();
                        DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.FileIntegrityError), MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                    }));
                }
            }
        }

        private async void AsyncGetRoGeCert(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (ReUploadFilesParam)input;

            //get RO public cert from AD
            var hasNetworkIssue = false;
            bool success;
            var sessionValid = true;
            var cert = "";
            try
            {
                var getCert = await ApiHelper.GetCert(new GetCert
                {
                    UserId = _clientRequest.RequestingOfficer.Id,
                    CertType = CertType.GE.ToString()
                });
                AsyncLoggerDebug(string.Format(" - getCert: {0}", JsonConvert.SerializeObject(getCert)));
                cert = getCert.Item1;
                sessionValid = getCert.Item2;
                success = true;
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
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
                AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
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
                AsyncLoggerInfo(string.Format(" - Msg: GetROGECert: {0}", success));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.GetGeCertError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                var decryptedFilesFolder = Path.Combine(_downloadTempFolder, _clientRequest.RequestCode, "unzip");
                AsyncLoggerDebug(string.Format(" - decryptedFilesFolder: {0}", decryptedFilesFolder));
                var fileObjects = FileHelper.GetFileObjectsFromFolder(decryptedFilesFolder);
                AsyncLoggerDebug(string.Format(" - fileObjects: {0}", JsonConvert.SerializeObject(fileObjects)));
                //new thread to sign and encrypt files
                var signEncryptParam = new SignEncryptParam
                {
                    FileList = fileObjects,
                    ZipName = inputParam.FileName,
                    FolderPath = inputParam.TempFolderPath,
                    Cert = cert,
                    HasSign = true,
                    UserPin = inputParam.UserPin,
                    ProgressBar = inputParam.ProgressBar,
                    RequestParam = new RequestParam
                    {
                        FileName = inputParam.FileName,
                        RequestId = inputParam.RequestId,
                        TempFolderPath = inputParam.TempFolderPath,
                        Remark = inputParam.Remark,
                        Encryption = inputParam.Encryption
                    },
                };
                Thread newThread = new Thread(AsyncSignEncryptFilesFirst);
                newThread.Start(signEncryptParam);
            }
            AsyncLoggerDebug("-");
        }

        private void AsyncSignEncryptFilesFirst(object input)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");

            var inputParam = (SignEncryptParam)input;
            var success = false;
            bool exception = false;
            try
            {
                var signEncryptResult = FileHelper.SignEncryptFiles(inputParam.FileList, inputParam.ZipName, inputParam.FolderPath, inputParam.Cert,
                    inputParam.HasSign, inputParam.UserPin, _manualPinInput, inputParam.RequestParam.Encryption);
                Log.Debug(string.Format(" - signEncryptResult: {0}", JsonConvert.SerializeObject(signEncryptResult)));
                success = signEncryptResult.Item1;
            }
            catch (Exception e)
            {
                Log.Error($"{methodName}: { e.Message} ");
                exception = true;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.Sig1SignEncryptError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }

            Log.Debug(string.Format(" - success: {0}", success));
            if (!success)
            {
                Log.Info($"{methodName}: SignEncryptFile: {success} ");
                if (!exception)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        inputParam.ProgressBar.Close();
                        DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.Sig1SignEncryptError), MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                    }));
                }
            }
            else
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    //new thread to upload files
                    var uploadFilesParam = new UploadFilesParam()
                    {
                        RequestParam = inputParam.RequestParam,
                        ProgressBar = inputParam.ProgressBar,
                        UserPin = inputParam.UserPin
                    };
                    Thread newThread = new Thread(AsyncUploadFilesFirst);
                    newThread.Start(uploadFilesParam);
                }));
            }
            Log.Debug(methodName + "-");
        }

        private async void AsyncUploadFilesFirst(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (UploadFilesParam) input;
            var hasNetworkIssue = false;
            //upload files
            var zipFilePath = Path.Combine(inputParam.RequestParam.TempFolderPath, inputParam.RequestParam.FileName);
            AsyncLoggerDebug(string.Format(" - zipFilePath: {0}", zipFilePath));
            var uploadLogRo = new List<string>();
            var uploadResultRo = false;
            var sessionValid = true;
            var chunkUpload = false;
            try
            {
                var uploadFile = await ApiHelper.UploadFileAsync(zipFilePath, inputParam.RequestParam.RequestId,
                    Folder.Requester.ToString(), inputParam.RequestParam.TempFolderPath);
                AsyncLoggerDebug(string.Format(" - uploadFile: {0}", uploadFile));
                uploadLogRo = uploadFile.Item1;
                sessionValid = uploadFile.Item2;
                chunkUpload = uploadFile.Item3;
                if (sessionValid && chunkUpload)
                {
                    var uploadHash = await ApiHelper.UploadHashAsync(inputParam.RequestParam.RequestId, UtilsHelper.GetFileHash(zipFilePath, HashAlgoEnum.SHA256),
                        Folder.Requester.ToString());
                    uploadResultRo = uploadHash.Item1;
                    sessionValid = uploadHash.Item2;
                    AsyncLoggerDebug(string.Format(" - uploadHash: {0}", uploadHash));
                }
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }

            File.Delete(zipFilePath);
            FileHelper.DeleteTempFolder(Path.Combine(inputParam.RequestParam.TempFolderPath, "temp"));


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
            else if (!uploadResultRo)
            {
                /*var deleteFile = await ApiHelper.DeleteFileAsync(inputParam.RequestParam.RequestId,
                    Folder.Requester.ToString());*/
                AsyncLoggerInfo(string.Format(" - Msg: UploadResultRO: {0}", uploadResultRo));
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
                    //new thread to get AS cert
                    var reUploadFilesParam = new ReUploadFilesParam()
                    {
                        FileName = inputParam.RequestParam.FileName,
                        RequestId = inputParam.RequestParam.RequestId,
                        UserPin = inputParam.UserPin,
                        TempFolderPath = inputParam.RequestParam.TempFolderPath,
                        ProgressBar = inputParam.ProgressBar,
                        Remark = inputParam.RequestParam.Remark,
                        Encryption = inputParam.RequestParam.Encryption
                    };
                    Thread newThread = new Thread(AsyncGetAsCert);
                    newThread.Start(reUploadFilesParam);
                }));
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncGetAsCert(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (ReUploadFilesParam) input;
            //get AS public cert from AD
            var hasNetworkIssue = false;
            bool success;
            var asCert = "";
            var sessionValid = true;
            try
            {
                var getAsGeCert = await ApiHelper.GetAsGeCert();
                AsyncLoggerDebug(string.Format(" - getAsGeCert: {0}", getAsGeCert));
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
            else if (!success)
            {
                AsyncLoggerInfo(string.Format(" - Msg: GetASCert: {0}", success));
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
                    var decryptedFilesFolder = Path.Combine(_downloadTempFolder, _clientRequest.RequestCode, "unzip");
                    AsyncLoggerDebug(string.Format(" - decryptedFilesFolder: {0}", decryptedFilesFolder));
                    var fileObjects = FileHelper.GetFileObjectsFromFolder(decryptedFilesFolder);
                    AsyncLoggerDebug(string.Format(" - fileObjects: {0}", fileObjects));

                    //new thread to sign and encrypt files with AS cert
                    var signEncryptParam = new SignEncryptParam
                    {
                        FileList = fileObjects,
                        ZipName = inputParam.FileName,
                        FolderPath = inputParam.TempFolderPath,
                        Cert = asCert,
                        HasSign = true,
                        UserPin = inputParam.UserPin,
                        ProgressBar = inputParam.ProgressBar,
                        RequestParam = new RequestParam
                        {
                            FileName = inputParam.FileName,
                            RequestId = inputParam.RequestId,
                            TempFolderPath = inputParam.TempFolderPath,
                            Remark = inputParam.Remark,
                            Encryption = inputParam.Encryption
                        }
                    };
                    Thread newThread2 = new Thread(AsyncSignEncryptFilesSecond);
                    newThread2.Start(signEncryptParam);
                }));
            }
            AsyncLoggerDebug("-");
        }

        private void AsyncSignEncryptFilesSecond(object input)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");

            var inputParam = (SignEncryptParam) input;
            var success = false;
            try
            {
                var signEncryptResult = FileHelper.SignEncryptFiles(inputParam.FileList, inputParam.ZipName, inputParam.FolderPath, inputParam.Cert,
                    inputParam.HasSign, inputParam.UserPin, _manualPinInput, inputParam.RequestParam.Encryption);
                success = signEncryptResult.Item1;
            }
            catch (Exception e)
            {
                success = false;
                Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e.Message));
            }

            if (!success)
            {
                Log.Info(string.Format(" Method: {0} - Msg: SignEncryptResult: {1}", new StackTrace().GetFrame(0).GetMethod().Name, success));
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.Sig2SignEncryptError), MessageBoxButton.OK);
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
                        ProgressBar = inputParam.ProgressBar,
                        UserPin = inputParam.UserPin
                    };
                    Thread newThread = new Thread(AsyncUploadFilesSecond);
                    newThread.Start(uploadFilesParam);
                }));
            }
            Log.Debug(methodName + "-");
        }

        private async void AsyncUploadFilesSecond(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (UploadFilesParam)input;
            var hasNetworkIssue = false;

            //upload files
            var zipFilePath = Path.Combine(inputParam.RequestParam.TempFolderPath, inputParam.RequestParam.FileName);
            AsyncLoggerDebug(string.Format(" - zipFilePath: {0}", zipFilePath));
            var uploadLogAs = new List<string>();
            var uploadResultAs = false;
            var sessionValid = true;
            var chunkUpload = false;
            try
            {
                var uploadFile = await ApiHelper.UploadFileAsync(zipFilePath, inputParam.RequestParam.RequestId,
                    Folder.AS.ToString(), inputParam.RequestParam.TempFolderPath);
                AsyncLoggerDebug(string.Format(" - uploadFile: {0}", uploadFile));
                uploadLogAs = uploadFile.Item1;
                sessionValid = uploadFile.Item2;
                chunkUpload = uploadFile.Item3;
                if (sessionValid && chunkUpload)
                {
                    var uploadHash = await ApiHelper.UploadHashAsync(inputParam.RequestParam.RequestId, UtilsHelper.GetFileHash(zipFilePath, HashAlgoEnum.SHA256),
                        Folder.AS.ToString());
                    AsyncLoggerDebug(string.Format(" - uploadHash: {0}", uploadHash));
                    uploadResultAs = uploadHash.Item1;
                    sessionValid = uploadHash.Item2;
                }
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                hasNetworkIssue = true;
            }
            
            FileHelper.DeleteTempFolder(Path.Combine(_downloadTempFolder, _clientRequest.RequestCode));
            FileHelper.DeleteTempFolder(inputParam.RequestParam.TempFolderPath);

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
            else if (!uploadResultAs)
            {
                var deleteFile = await ApiHelper.DeleteFileAsync(inputParam.RequestParam.RequestId,
                    Folder.Requester.ToString());
                AsyncLoggerInfo(string.Format(" - Msg: UploadResultAS: {0}", uploadResultAs));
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
                    //new thread approve request
                    var approveRequestParam = new ApproveRequestParam()
                    {
                        Remark = inputParam.RequestParam.Remark,
                        ProgressBar = inputParam.ProgressBar
                    };
                    Thread newThread = new Thread(AsyncApproveRequest);
                    newThread.Start(approveRequestParam);
                }));
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncApproveRequest(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (ApproveRequestParam) input;
            //approve request api
            var approveNetworkFails = false;
            var approveResult = false;
            var sessionValid = true;
            try
            {
                var approveRequest = await ApiHelper.ApproveRequest(new Request
                {
                    RequestId = _requestId,
                    Remarks = inputParam.Remark
                });
                AsyncLoggerDebug(string.Format(" - approveRequest: {0}", approveRequest));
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
                AsyncLoggerInfo(string.Format(" - Msg: SessionValid: {0}", sessionValid));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (approveResult)
            {
                AsyncLoggerDebug(string.Format(" - approveResult: {0}", approveResult));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", "Request has been approved.", MessageBoxButton.OK);
                    _mainWindow.ReloadOrBackPage();
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                AsyncLoggerInfo(string.Format(" - Msg: ApproveResult: {0}", approveResult));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.UploadFilesErrorMsg, SessionData.ApproveRequestError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            AsyncLoggerDebug("-");
        }

        private async void AsyncPutFilesInStoreFolder(object input)
        {
            AsyncLoggerDebug("+");
            var inputParam = (InHouseAppParam) input;
            var inHouseAppHelper = inputParam.InHouseAppHelper;
            AsyncLoggerDebug(string.Format(" - inHouseAppHelper: {0}", inHouseAppHelper));
            inHouseAppHelper.CheckAndCreateFolder();
            var hasNetworkIssue = false;
            var downloadFileSuccess = false;
            var fileHash = new FileHash();
            var sessionValid = true;
            var fileExist = true;
            try
            {
                if (inputParam.VvipLevel == 0)
                {
                    //normal user
                    var downloadFileResult = await ApiHelper.DownloadFileAsync(inputParam.RequestId, inputParam.Role.ToString(), inputParam.PNPDeviceID);
                    AsyncLoggerDebug(string.Format(" - downloadFileResult: {0}", JsonConvert.SerializeObject(downloadFileResult)));
                    downloadFileSuccess = downloadFileResult.Item1;
                    fileHash = downloadFileResult.Item2;
                    sessionValid = downloadFileResult.Item3;
                    fileExist = downloadFileResult.Item4;
                }
                else
                {
                    //vvip user
                    var downloadFileResult = await ApiHelper.DownloadFileVvipAsync(inputParam.RequestId, inputParam.PNPDeviceID);
                    AsyncLoggerDebug(string.Format(" - downloadFileResult: {0}", JsonConvert.SerializeObject(downloadFileResult)));
                    downloadFileSuccess = downloadFileResult.Item1;
                    fileHash = downloadFileResult.Item2;
                    sessionValid = downloadFileResult.Item3;
                }
            }
            catch (Exception e)
            {
                AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                var tempFolderPath = Path.Combine(inHouseAppHelper.StoreFolder, "temp");
                if (Directory.Exists(tempFolderPath))
                {
                    Directory.Delete(tempFolderPath, true);
                }
                hasNetworkIssue = true;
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
                AsyncLoggerInfo(string.Format(" - Msg:SessionValid: {0}", sessionValid));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                    reconnectionMessageBox.Show();
                }));
            }
            else if (!fileExist)
            {
                AsyncLoggerInfo(string.Format(" - Msg: File exist: {0}", fileExist));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.FileNotExist), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else if (!downloadFileSuccess)
            {
                AsyncLoggerInfo(string.Format(" - Msg: DownloadFile: {0}", downloadFileSuccess));
                await Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.DownloadFileError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                var hasNetworkIssue2 = false;
                var fileParts = new List<string>();
                var sessionValidChunk = true;
                try
                {
                    var downloadChunk = await ApiHelper.DownloadChunk(fileHash.fileChunks, inHouseAppHelper.StoreFolder);
                    AsyncLoggerDebug(string.Format(" - downloadChunk: {0}", JsonConvert.SerializeObject(downloadChunk)));
                    fileParts = downloadChunk.Item1;
                    sessionValidChunk = downloadChunk.Item2;
                }
                catch (Exception e)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                    var tempFolderPath = Path.Combine(inHouseAppHelper.StoreFolder, "temp");
                    if (Directory.Exists(tempFolderPath))
                    {
                        Directory.Delete(tempFolderPath, true);
                    }
                    hasNetworkIssue2 = true;
                }

                if (hasNetworkIssue2)
                {
                    AsyncLoggerInfo(string.Format(" - Msg:  NetworkIssue: {0}, DowloadFile: {1}", hasNetworkIssue2, downloadFileSuccess));
                    await Dispatcher.BeginInvoke(new Action(() =>
                    {
                        inputParam.ProgressBar.Close();
                        var reconnectionMessageBox = new ReconnectionMessageBox(_main, true, SessionData.NetworkError);
                        reconnectionMessageBox.Show();
                    }));
                }
                else if (!sessionValidChunk)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: SessionValidChunk: {0}", sessionValidChunk));
                    await Dispatcher.BeginInvoke(new Action(() =>
                    {
                        inputParam.ProgressBar.Close();
                        var reconnectionMessageBox = new ReconnectionMessageBox(_main, false, SessionData.SessionInvalidError);
                        reconnectionMessageBox.Show();
                    }));
                }
                else
                {
                    bool mergeResult = FileHelper.MergeFiles(fileParts, fileHash.hash);
                    AsyncLoggerDebug(string.Format(" - mergeResult: {0}", mergeResult));
                    //new thread to Decrypt files
                    inputParam.MergeResult = mergeResult;
                    if (mergeResult)
                    {
                        Thread newThread = new Thread(AsyncDecryptFilesForInHouseApp);
                        newThread.Start(inputParam);
                    } 
                    else
                    {
                        AsyncLoggerInfo(string.Format(" - Msg: MergeResult: {0}", mergeResult));
                        await Dispatcher.BeginInvoke(new Action(() =>
                        {
                            inputParam.ProgressBar.Close();
                            DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.MergeFileError), MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                        }));
                    }
                }
            }
            AsyncLoggerDebug("-");
        }

        private void AsyncDecryptFilesForInHouseApp(object input)
        {
            var inputParam = (InHouseAppParam) input;
            var inHouseAppHelper = inputParam.InHouseAppHelper;
            AsyncLoggerDebug(string.Format(" - inHouseAppHelper: {0}", inHouseAppHelper));
            var decryptSuccess = true;
            var fileName = _clientRequest.RequestCode + "-approve.zip";
            var filePath = Path.Combine(inHouseAppHelper.StoreFolder, fileName);
            AsyncLoggerDebug(string.Format(" - filePath: {0}", filePath));
            try
            {
                if (inputParam.VvipLevel == 0)
                {
                    //normal user
                    try
                    {
                        var decryptResult = FileHelper.DecryptFilesForInHouseApp(inHouseAppHelper.StoreFolder, filePath, inputParam.UserPin, _manualPinInput);
                        AsyncLoggerDebug(string.Format(" - decryptResult: {0}", decryptResult));
                        decryptSuccess = decryptResult.Item1;
                    }
                    catch (Exception e)
                    {
                        decryptSuccess = false;
                        Log.Info($"{new StackTrace().GetFrame(0).GetMethod().Name}: {e.Message}");
                        var zipFilesFolder = Path.Combine(inHouseAppHelper.StoreFolder, "temp");
                        FileHelper.DeleteTempFolder(zipFilesFolder);
                        File.Delete(filePath);
                    }
                }
                else
                {
                    //vvip user
                    //check local vvip folder exist
                    var exist = inputParam.InHouseAppHelper.LocalVvipFilesExist(inputParam.RequestCode);
                    AsyncLoggerDebug(string.Format(" - exist: {0}", exist));
                    if (exist)
                    {
                        //Move files from local to store folder
                        inputParam.InHouseAppHelper.MoveVvipFileFromLocalToStore(inputParam.RequestCode);

                        //unzip sig files
                        inputParam.InHouseAppHelper.UnzipSigZip(filePath);
                    }
                    else
                    {
                        Log.Info(string.Format(" FolderExist: {0}", exist));
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            inputParam.ProgressBar.Close();
                            DrwsMessageBox.Show(_main, "", "Unable to locate the local VVIP request folder", MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                        }));
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                decryptSuccess = false;
                Log.Info($"{new StackTrace().GetFrame(0).GetMethod().Name}: {e.Message}");
                var tempFolderPath = Path.Combine(inHouseAppHelper.StoreFolder, "temp");
                if (Directory.Exists(tempFolderPath))
                {
                    Directory.Delete(tempFolderPath, true);
                }
            }
            AsyncLoggerDebug(string.Format(" - decryptSuccess: {0}", decryptSuccess));
            if (!decryptSuccess)
            {
                var zipFilesFolder = Path.Combine(inHouseAppHelper.StoreFolder, "temp");
                FileHelper.DeleteTempFolder(zipFilesFolder);
                File.Delete(filePath);
                Log.Info(string.Format(" Method: {0} - Msg: Decrypt {1}", new StackTrace().GetFrame(0).GetMethod().Name, decryptSuccess));
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    inputParam.ProgressBar.Close();
                    DrwsMessageBox.Show(_main, "", string.Format("{0} ({1})", SessionData.DownloadFilesErrorMsg, SessionData.DecryptFileError), MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                }));
            }
            else
            {
                var existingFilesList = inHouseAppHelper.CheckFilesExistingInFlashGuard(inputParam.Destination);
                AsyncLoggerDebug(string.Format(" - existingFilesList: {0}", existingFilesList));
                if (existingFilesList.Count > 0)
                {
                    if (existingFilesList.Count < 4)
                    {
                        StringBuilder bld = new StringBuilder();
                        foreach (var file in existingFilesList)
                        {
                            bld.Append(file);
                            bld.Append(", ");
                        }
                        var fileListStr = bld.ToString();

                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            inputParam.ProgressBar.Close();
                            var result = DrwsMessageBox.Show(_main, "",
                                $"The following files: {fileListStr} already exist in flash guard, do you want to overwrite the files?",
                                MessageBoxButton.YesNo);
                            if (result == MessageBoxResult.Yes)
                            {
                                inHouseAppHelper.CreateTextFileInSendFolder(_clientRequest.Id, inputParam.Destination,
                                    _clientRequest.ApprovingOfficer.AccountName);
                                var progressBar4 = new RoDecryptionProgressBar(_main, inputParam.Destination);
                                progressBar4.Show();
                                progressBar4.PollingStatusFile();
                                _mainWindow.CancelBlurBackground();
                            }
                            else
                            {
                                inHouseAppHelper.CleanStoreReceiveFolder();
                                _mainWindow.CancelBlurBackground();
                            }
                        }));
                    }
                    else
                    {
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            inputParam.ProgressBar.Close();
                            var result = DrwsMessageBox.Show(_main, "",
                                $"There are {existingFilesList.Count} files that already exists in flash guard. Do you want to overwrite the files?",
                                MessageBoxButton.YesNo);
                            if (result == MessageBoxResult.Yes)
                            {
                                inHouseAppHelper.CreateTextFileInSendFolder(_clientRequest.Id, inputParam.Destination,
                                    _clientRequest.ApprovingOfficer.AccountName);
                                var progressBar4 = new RoDecryptionProgressBar(_main, inputParam.Destination);
                                progressBar4.Show();
                                progressBar4.PollingStatusFile();
                                _mainWindow.CancelBlurBackground();
                            }
                            else
                            {
                                inHouseAppHelper.CleanStoreReceiveFolder();
                                _mainWindow.CancelBlurBackground();
                            }
                        }));
                    }
                }
                else
                {
                    inHouseAppHelper.CreateTextFileInSendFolder(_clientRequest.Id, inputParam.Destination,
                        _clientRequest.ApprovingOfficer.AccountName);
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        inputParam.ProgressBar.Close();
                        var progressBar4 = new RoDecryptionProgressBar(_main, inputParam.Destination);
                        progressBar4.Show();
                        progressBar4.PollingStatusFile();
                        _mainWindow.CancelBlurBackground();
                    }));
                }
            }
        }

        #endregion PrivateMethods

        #region BindingProperties

        private Visibility _approveRejectButtonVisibility;

        public Visibility ApproveRejectButtonVisibility
        {
            get { return _approveRejectButtonVisibility; }
            set
            {
                _approveRejectButtonVisibility = value;
                OnPropertyChanged("ApproveRejectButtonVisibility");
            }
        }
        private Visibility _newInterfaceVisible;

        public Visibility NewInterfaceVisible
        {
            get { return _newInterfaceVisible; }
            set
            {
                _newInterfaceVisible = value;
                OnPropertyChanged("NewInterfaceVisible");
            }
        }

        private Visibility _oldInterfaceVisible;

        public Visibility OldInterfaceVisible
        {
            get { return _oldInterfaceVisible; }
            set
            {
                _oldInterfaceVisible = value;
                OnPropertyChanged("OldInterfaceVisible");
            }
        }
        private Visibility _newApprovedInterfaceVisible;

        public Visibility NewApprovedInterfaceVisible
        {
            get { return _newApprovedInterfaceVisible; }
            set
            {
                _newApprovedInterfaceVisible = value;
                OnPropertyChanged("_NwApprovedInterfaceVisible");
            }
        }

        private Visibility _backButtonVisibility;

        public Visibility BackButtonVisibility 
        {
            get { return _backButtonVisibility; }
            set
            {
                _backButtonVisibility = value;
                OnPropertyChanged("BackButtonVisibility");
            }
        }

        private Visibility _aoApprovedEmailDestination;

        public Visibility AoApprovedEmailDestination
        {
            get { return _aoApprovedEmailDestination; }
            set
            {
                _aoApprovedEmailDestination = value;
                OnPropertyChanged("AoApprovedEmailDestination");
            }
        }

         private Visibility _aoApprovedFgDestination;

        public Visibility AoApprovedFgDestination
        {
            get { return _aoApprovedFgDestination; }
            set
            {
                _aoApprovedFgDestination = value;
                OnPropertyChanged("AoApprovedFgDestination");
            }
        }


        private Visibility _downloadButtonVisibility;

        public Visibility DownloadButtonVisibility
        {
            get { return _downloadButtonVisibility; }
            set
            {
                _downloadButtonVisibility = value;
                OnPropertyChanged("DownloadButtonVisibility");
            }
        }

        private Visibility _inHouseAppButtonsVisibility;

        public Visibility InHouseAppButtonsVisibility
        {
            get { return _inHouseAppButtonsVisibility; }
            set
            {
                _inHouseAppButtonsVisibility = value;
                OnPropertyChanged("InHouseAppButtonsVisibility");
            }
        }

        private Visibility _remarkVisibility;

        public Visibility RemarkVisibility
        {
            get { return _remarkVisibility; }
            set
            {
                _remarkVisibility = value;
                OnPropertyChanged("RemarkVisibility");
            }
        }

        private Visibility _requesterVisibility;

        public Visibility RequesterVisibility
        {
            get { return _requesterVisibility; }
            set
            {
                _requesterVisibility = value;
                OnPropertyChanged("RequesterVisibility");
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

        private Visibility _cancelButtonVisibility;

        public Visibility CancelButtonVisibility
        {
            get { return _cancelButtonVisibility; }
            set
            {
                _cancelButtonVisibility = value;
                OnPropertyChanged("CancelButtonVisibility");
            }
        }

        private RequestModel _request;

        public RequestModel Request
        {
            get { return _request; }
            set
            {
                _request = value;
                OnPropertyChanged("Request");
            }
        }

        private ObservableCollection<FileModel> _files;

        public ObservableCollection<FileModel> Files
        {
            get { return _files; }
            set
            {
                _files = value;
                OnPropertyChanged("Files");
            }
        }

        private string _downloadButtonText;

        public string DownloadButtonText
        {
            get { return _downloadButtonText; }
            set
            {
                _downloadButtonText = value;
                OnPropertyChanged("DownloadButtonText");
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

        private Visibility _vvipSlashVisibility;

        public Visibility VvipSlashVisibility
        {
            get { return _vvipSlashVisibility; }
            set
            {
                _vvipSlashVisibility = value;
                OnPropertyChanged("VvipSlashVisibility");
            }
        }

        private Visibility _vvipRoVisibility;

        public Visibility VvipRoVisibility
        {
            get { return _vvipRoVisibility; }
            set
            {
                _vvipRoVisibility = value;
                OnPropertyChanged("VvipRoVisibility");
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

        private string _noHeight;

        public string NOHeight
        {
            get { return _noHeight; }
            set
            {
                _noHeight = value;
                OnPropertyChanged("NOHeight");
            }
        }

        #endregion BindingProperties
    }
}
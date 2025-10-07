using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using KIPFileDecryption.Helper;
using KIPFileDecryption.Interface;
using KIPFileDecryption.Models;
using Library;
using log4net;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for RoDecryptionProgressBar.xaml
    /// </summary>
    public partial class RoDecryptionProgressBar : Window, INotifyPropertyChanged
    {
        public RoDecryptionProgressBar(Window main, string destination)
        {
            InitializeComponent();
            DataContext = this;
            _destination = destination;

            JobDescriptionVisibility = Visibility.Hidden;
            ErrorVisibility = Visibility.Hidden;
            CurrentFileVisibility = Visibility.Hidden;
            StatusInProgressVisibility = Visibility.Hidden;
            StatusSuccessVisibility = Visibility.Hidden;
            StatusErrorVisibility = Visibility.Hidden;
            TotalErrorVisibility = Visibility.Hidden;
            ProgressBarVisibility = Visibility.Visible;
            ButtonVisibility = Visibility.Hidden;
            Owner = main;
        }

        #region PrivateProperties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        public event PropertyChangedEventHandler PropertyChanged;
        private readonly string _destination;

        #endregion PrivateProperties

        #region Events

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        #endregion Events

        #region PrivateMethod

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private Tuple<bool, bool> CheckStatusFile()
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            var apiBase = ConfigHelper.GetString("ApiBase");
            var inHouseAppHelper = new InHouseAppHelper(apiBase);
            var statusStr = inHouseAppHelper.ReadStatusFile();
            if (string.IsNullOrEmpty(statusStr))
            {
                return new Tuple<bool, bool>(false, false);
            }
            var jobStatusFile = InHouseAppHelper.ProcessStatusString(statusStr);

            // Job status is ERROR
            if (jobStatusFile.Title == JobStatus.ERROR.ToString() && jobStatusFile.FileStatuses == null || jobStatusFile.FileStatuses.Count == 0)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    TotalErrorMsg = jobStatusFile.Description;
                    JobDescriptionVisibility = Visibility.Hidden;
                    ErrorVisibility = Visibility.Visible;
                    CurrentFileVisibility = Visibility.Hidden;
                    StatusInProgressVisibility = Visibility.Hidden;
                    StatusSuccessVisibility = Visibility.Hidden;
                    StatusErrorVisibility = Visibility.Hidden;
                    TotalErrorVisibility = Visibility.Visible;
                    ProgressBarVisibility = Visibility.Hidden;
                    ButtonVisibility = Visibility.Visible;
                }));

                Log.Debug(methodName + "-");
                return new Tuple<bool, bool>(true, false);
            }

            // Job status is INITIALIZING or RUNNING
            if ((jobStatusFile.Title == JobStatus.INITIALIZING.ToString() || jobStatusFile.Title == JobStatus.RUNNING.ToString()) && jobStatusFile.FileStatuses != null && jobStatusFile.FileStatuses.Count != 0)
            {
                //get the first Queued file index, if no queue file, index minus 1
                var firstQueuedIndex = 0;
                var hasQueued = false;
                foreach (var fileStatusFile in jobStatusFile.FileStatuses)
                {
                    if (fileStatusFile.StatusTitle != FileStatus.QUEUED.ToString())
                    {
                        firstQueuedIndex++;
                    }
                    else
                    {
                        hasQueued = true;
                        break;
                    }
                }
                if (!hasQueued)
                {
                    firstQueuedIndex--;
                }

                FileStatusFile current;
                if (hasQueued)
                {
                    current = firstQueuedIndex == 0 ? jobStatusFile.FileStatuses[firstQueuedIndex] : jobStatusFile.FileStatuses[firstQueuedIndex - 1];
                }
                else
                {
                    current = jobStatusFile.FileStatuses[firstQueuedIndex];
                }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    JobDescription = $"Decrypting {jobStatusFile.FileStatuses.Count} item(s) to {_destination}";
                    CurrentFile = current.FileName;
                    StatusInProgressMsg = jobStatusFile.Description;
                    JobDescriptionVisibility = Visibility.Visible;
                    ErrorVisibility = Visibility.Hidden;
                    CurrentFileVisibility = Visibility.Visible;
                    StatusInProgressVisibility = Visibility.Visible;
                    StatusSuccessVisibility = Visibility.Hidden;
                    StatusErrorVisibility = Visibility.Hidden;
                    TotalErrorVisibility = Visibility.Hidden;
                    ProgressBarVisibility = Visibility.Visible;
                    ButtonVisibility = Visibility.Hidden;
                }));

                Log.Debug(methodName + "-");
                return new Tuple<bool, bool>(false, false);
            }

            // Job status is COMPLETED
            if (jobStatusFile.Title == JobStatus.COMPLETED.ToString())
            {
                var errorFiles = jobStatusFile.FileStatuses.Count(x => x.StatusTitle == FileStatus.ERROR.ToString());
                var current = jobStatusFile.FileStatuses.Last();
                if (errorFiles == 0)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        JobDescription = $"Decrypting {jobStatusFile.FileStatuses.Count} item(s) to {_destination}";
                        CurrentFile = current.FileName;
                        StatusSuccessMsg = $"{jobStatusFile.FileStatuses.Count} file(s) successfully decrypted";
                        JobDescriptionVisibility = Visibility.Visible;
                        ErrorVisibility = Visibility.Hidden;
                        CurrentFileVisibility = Visibility.Visible;
                        StatusInProgressVisibility = Visibility.Hidden;
                        StatusSuccessVisibility = Visibility.Visible;
                        StatusErrorVisibility = Visibility.Hidden;
                        TotalErrorVisibility = Visibility.Hidden;
                        ProgressBarVisibility = Visibility.Hidden;
                        ButtonVisibility = Visibility.Visible;
                    }));

                    Log.Debug(methodName + "-");
                    return new Tuple<bool, bool>(true, false);
                }
                else
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        JobDescription = $"Decrypting {jobStatusFile.FileStatuses.Count} item(s) to {_destination}";
                        CurrentFile = current.FileName;
                        StatusSuccessMsg = $"{jobStatusFile.FileStatuses.Count - errorFiles} file(s) successfully decrypted";
                        StatusErrorMsg = $"{errorFiles} file(s) failed";
                        JobDescriptionVisibility = Visibility.Visible;
                        ErrorVisibility = Visibility.Hidden;
                        CurrentFileVisibility = Visibility.Visible;
                        StatusInProgressVisibility = Visibility.Hidden;
                        StatusSuccessVisibility = Visibility.Visible;
                        StatusErrorVisibility = Visibility.Visible;
                        TotalErrorVisibility = Visibility.Hidden;
                        ProgressBarVisibility = Visibility.Hidden;
                        ButtonVisibility = Visibility.Visible;
                    }));

                    Log.Debug(methodName + "-");
                    return new Tuple<bool, bool>(true, true);
                }
            }
            Log.Debug(methodName + "-");
            return new Tuple<bool, bool>(false, false);
        }

        private void Processing()
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            var complete = false;
            while (!complete)
            {
                var checkStatusFileResult = CheckStatusFile();
                complete = checkStatusFileResult.Item1;
            }
            
            var apiBase = ConfigHelper.GetString("ApiBase");
            var inHouseAppHelper = new InHouseAppHelper(apiBase);
            inHouseAppHelper.CleanStoreReceiveFolder();
            Log.Debug(methodName + "-");
        }

        #endregion PrivateMethod

        #region PublicMethods

        public void PollingStatusFile()
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            var thread = new Thread(Processing);
            thread.Start();
            Log.Debug(methodName + "-");
        }

        #endregion PublicMethods

        #region BindingProperties

        private string _jobDescription;

        public string JobDescription
        {
            get { return _jobDescription; }
            set
            {
                _jobDescription = value;
                OnPropertyChanged("JobDescription");
            }
        }

        private Visibility _jobDescriptionVisibility;

        public Visibility JobDescriptionVisibility
        {
            get { return _jobDescriptionVisibility; }
            set
            {
                _jobDescriptionVisibility = value;
                OnPropertyChanged("JobDescriptionVisibility");
            }
        }

        private Visibility _errorVisibility;

        public Visibility ErrorVisibility
        {
            get { return _errorVisibility; }
            set
            {
                _errorVisibility = value;
                OnPropertyChanged("ErrorVisibility");
            }
        }

        private string _currentFile;

        public string CurrentFile
        {
            get { return _currentFile; }
            set
            {
                _currentFile = "File Name: " + value;
                OnPropertyChanged("CurrentFile");
            }
        }

        private Visibility _currentFileVisibility;

        public Visibility CurrentFileVisibility
        {
            get { return _currentFileVisibility; }
            set
            {
                _currentFileVisibility = value;
                OnPropertyChanged("CurrentFileVisibility");
            }
        }

        private string _statusInProgressMsg;

        public string StatusInProgressMsg
        {
            get { return _statusInProgressMsg; }
            set
            {
                _statusInProgressMsg = "Status: " + value;
                OnPropertyChanged("StatusInProgressMsg");
            }
        }

        private Visibility _statusInProgressVisibility;

        public Visibility StatusInProgressVisibility
        {
            get { return _statusInProgressVisibility; }
            set
            {
                _statusInProgressVisibility = value;
                OnPropertyChanged("StatusInProgressVisibility");
            }
        }

        private string _statusSuccessMsg;

        public string StatusSuccessMsg
        {
            get { return _statusSuccessMsg; }
            set
            {
                _statusSuccessMsg = "Status: " + value;
                OnPropertyChanged("StatusSuccessMsg");
            }
        }

        private Visibility _statusSuccessVisibility;

        public Visibility StatusSuccessVisibility
        {
            get { return _statusSuccessVisibility; }
            set
            {
                _statusSuccessVisibility = value;
                OnPropertyChanged("StatusSuccessVisibility");
            }
        }

        private string _statusErrorMsg;

        public string StatusErrorMsg
        {
            get { return _statusErrorMsg; }
            set
            {
                _statusErrorMsg = value;
                OnPropertyChanged("StatusErrorMsg");
            }
        }

        private Visibility _statusErrorVisibility;

        public Visibility StatusErrorVisibility
        {
            get { return _statusErrorVisibility; }
            set
            {
                _statusErrorVisibility = value;
                OnPropertyChanged("StatusErrorVisibility");
            }
        }

        private string _totalErrorMsg;

        public string TotalErrorMsg
        {
            get { return _totalErrorMsg; }
            set
            {
                _totalErrorMsg = "Error: " + value;
                OnPropertyChanged("TotalErrorMsg");
            }
        }

        private Visibility _totalErrorVisibility;

        public Visibility TotalErrorVisibility
        {
            get { return _totalErrorVisibility; }
            set
            {
                _totalErrorVisibility = value;
                OnPropertyChanged("TotalErrorVisibility");
            }
        }

        private Visibility _progressBarVisibility;

        public Visibility ProgressBarVisibility
        {
            get { return _progressBarVisibility; }
            set
            {
                _progressBarVisibility = value;
                OnPropertyChanged("ProgressBarVisibility");
            }
        }

        private Visibility _buttonVisibility;

        public Visibility ButtonVisibility
        {
            get { return _buttonVisibility; }
            set
            {
                _buttonVisibility = value;
                OnPropertyChanged("ButtonVisibility");
            }
        }

        #endregion BindingProperties
    }
}
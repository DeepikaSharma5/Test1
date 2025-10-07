using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using KIPFileDecryption.Data;
using KIPFileDecryption.Interface;
using KIPFileDecryption.Models;
using KIPFileDecryption.ViewModel;
using Library.Models;
using log4net;
using Microsoft.Win32;
using FileModel = KIPFileDecryption.ViewModel.FileModel;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for NewFiles.xaml
    /// </summary>
    public partial class NewFiles : Page, INotifyPropertyChanged
    {
        public NewFiles(IMainWindow mainWindow, MainWindow main)
        {
            InitializeComponent();
            DataContext = this;
            _mainWindow = mainWindow;
            _main = main;
            _metadata = SessionData.AppSettingData;
            FileModels = new List<FileModel>();

            ZeroRecordVisibility = GetZeroRecordVisibility();
            NotZeroRecordVisibility = GetNotZeroRecordVisibility();
            ListVisibility = GetListVisibility();
            HasFile = false;
        }

        #region Properties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        public event PropertyChangedEventHandler PropertyChanged;

        private readonly AppSettingData _metadata;
        private List<FileModel> FileModels { get; set; }
        private readonly IMainWindow _mainWindow;
        private MainWindow _main;

        #endregion Properties

        #region EventMethods

        private void FileList_OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            SessionData.ResetSessionTimer();
        }

        private void AddFilesButton_OnClick(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();

            if (FileModels.Count >= _metadata.MaxFilesPerRequest)
            {
                DrwsMessageBox.Show(_main, "", "The number of files allowed in this request has been reached. Please submit additional files in a new request.", MessageBoxButton.OK);
                _mainWindow.CancelBlurBackground();
                return;
            }
            var addFileDialog = new OpenFileDialog
            {
                //Filter = "Office Files(*.docx;*.xlsx;*.pptx;*.pdf)|*.docx;*.xlsx;*.pptx;*.pdf",
                Multiselect = true
            };

            if (addFileDialog.ShowDialog() == true)
            {
                var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
                progressBar.Show();
                if (addFileDialog.FileNames.Length + FileModels.Count > _metadata.MaxFilesPerRequest)
                {
                    progressBar.Close();
                    DrwsMessageBox.Show(_main, "", $"Maximum of {_metadata.MaxFilesPerRequest} files are allowed per request.", MessageBoxButton.OK);
                    _mainWindow.CancelBlurBackground();
                    return;
                }
                if (addFileDialog.FileNames.Length > 1)
                {
                    //check files
                    foreach (var filePath in addFileDialog.FileNames)
                    {
                        var fileSizeInMb = new FileInfo(filePath).Length / 1024f / 1024f;
                        var fileNameWithExtension = Path.GetFileName(filePath);
                        if (fileSizeInMb > _metadata.MaxFileSize && SessionData.User.VvipLevel == 0)
                        {
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", "One or more of the selected files exceed the allowed size limit.", MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                            return;
                        }

                        if (new FileInfo(addFileDialog.FileName).Length == 0)
                        {
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", "One or more of the selected files is 0 Kilobytes in size.", MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                            return;
                        }

                        if (FileModels.Any(x => x.PathAndName == filePath))
                        {
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", "One or more of the selected files are already added.", MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                            return;
                        }

                        if (FileModels.All(x => x.PathAndName != filePath) && FileModels.Any(x => x.NameType == fileNameWithExtension))
                        {
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", "One or more of the selected files are already added.", MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                            return;
                        }

                        if (fileNameWithExtension.Length > 150)
                        {
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", "One or more of the selected files name exceed 150 characters. Please shorten the name of the file(s).", MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                            return;
                        }

                        try
                        {
                            using (FileStream stream = new FileInfo(filePath).Open(FileMode.Open, FileAccess.Read, FileShare.None))
                            {
                                stream.Close();
                            }
                        }
                        catch (IOException)
                        {
                            progressBar.Close();
                            DrwsMessageBox.Show(_main, "", "One or more of the selected file(s) are currently open. Please close the file(s) and try again.", MessageBoxButton.OK);
                            _mainWindow.CancelBlurBackground();
                            return;
                        }
                    }

                    // add files if all the files checking are passed
                    foreach (var filePath in addFileDialog.FileNames)
                    {
                        var fileSizeInMb = new FileInfo(filePath).Length / 1024f / 1024f;
                        var fileName = Path.GetFileNameWithoutExtension(filePath);
                        FileModels.Add(new FileModel
                        {
                            IsSelected = false,
                            SequenceId = GetLatestSequenceId(),
                            Name = fileName,
                            Type = Path.GetExtension(filePath),
                            PathAndName = filePath,
                            FileSize = fileSizeInMb
                        });
                        RefreshFiles();
                        HasFile = true;
                    }
                }
                else
                {
                    var fileSizeInMb = new FileInfo(addFileDialog.FileName).Length / 1024f / 1024f;
                    var fileName = Path.GetFileNameWithoutExtension(addFileDialog.FileName);
                    var fileNameWithExtension = Path.GetFileName(addFileDialog.FileName);
                    if (fileSizeInMb > _metadata.MaxFileSize && SessionData.User.VvipLevel == 0)
                    {
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", "One or more of the selected files exceed the allowed size limit.", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    if (new FileInfo(addFileDialog.FileName).Length == 0)
                    {
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", "One or more of the selected files is 0 Kilobytes in size.", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    if (FileModels.Any(x => x.PathAndName == addFileDialog.FileName))
                    {
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", "One or more of the selected files are already added.", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    if (FileModels.All(x => x.PathAndName != addFileDialog.FileName) && FileModels.Any(x => x.NameType == fileNameWithExtension))
                    {
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", "One or more of the selected files are already added.", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    if (fileNameWithExtension.Length > 150)
                    {
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", "One or more of the selected files name exceed 150 characters. Please shorten the name of the file(s).", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    try
                    {
                        using (FileStream stream = new FileInfo(addFileDialog.FileName).Open(FileMode.Open, FileAccess.Read, FileShare.None))
                        {
                            stream.Close();
                        }
                    }
                    catch (IOException)
                    {
                        progressBar.Close();
                        DrwsMessageBox.Show(_main, "", "One or more of the selected file(s) are currently open. Please close the file(s) and try again.", MessageBoxButton.OK);
                        _mainWindow.CancelBlurBackground();
                        return;
                    }

                    FileModels.Add(new FileModel
                    {
                        IsSelected = false,
                        SequenceId = GetLatestSequenceId(),
                        Name = fileName,
                        Type = Path.GetExtension(addFileDialog.FileName),
                        PathAndName = addFileDialog.FileName,
                        FileSize = fileSizeInMb
                    });
                    RefreshFiles();
                    HasFile = true;
                }

                progressBar.Close();
                DrwsMessageBox.Show(_main, "", "File(s) has been successfully added.", MessageBoxButton.OK);
            }
            Log.Debug(methodName + "-");
            _mainWindow.CancelBlurBackground();
        }

        private void DeleteFilesButton_OnClick(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            _mainWindow.BlurBackground();
            if (!FileModels.Any(x => x.IsSelected))
            {
                DrwsMessageBox.Show(_main, "", "Please select at least one file to be deleted.", MessageBoxButton.OK);
                _mainWindow.CancelBlurBackground();
                return;
            }
            var result = DrwsMessageBox.Show(_main, "", "Do you want to delete the selected file(s)?",
                MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes)
            {
                DeleteSelectedFiles();
                AllCheckBox.IsChecked = false;
                RefreshFiles();
                HasFile = FileModels.Any();
                DrwsMessageBox.Show(_main, "", "File(s) has been successfully deleted.", MessageBoxButton.OK);
            }
            Log.Debug(methodName + "-");
            _mainWindow.CancelBlurBackground();
        }

        private void AllCheckBox_OnChecked(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            FileModels.ForEach(file => { file.IsSelected = true; });
            RefreshFiles();
            Log.Debug(methodName + "-");
        }

        private void AllCheckBox_OnUnchecked(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            FileModels.ForEach(file => { file.IsSelected = false; });
            RefreshFiles();
            Log.Debug(methodName + "-");
        }

        private void IsSelected_CheckChanged(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            SessionData.ResetSessionTimer();

            RefreshFiles();
            Log.Debug(methodName + "-");
        }

        #endregion EventMethods

        #region PrivateMethods

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void RefreshFiles()
        {
            BindingFileModels = new ObservableCollection<FileModel>(FileModels);
            ZeroRecordVisibility = GetZeroRecordVisibility();
            NotZeroRecordVisibility = GetNotZeroRecordVisibility();
            ListVisibility = GetListVisibility();
        }

        private void DeleteSelectedFiles()
        {
            FileModels.RemoveAll(x => x.IsSelected);
            ReassignSequenceId();
        }

        private int GetLatestSequenceId()
        {
            return FileModels.Any() ? FileModels.Select(x => x.SequenceId).Max() + 1 : 1;
        }

        private void ReassignSequenceId()
        {
            var sequenceId = 1;
            FileModels.ForEach(file => { file.SequenceId = sequenceId++; });
        }

        private Visibility GetZeroRecordVisibility()
        {
            var result = FileModels.Any() ? Visibility.Hidden : Visibility.Visible;

            return result;
        }
        private Visibility GetNotZeroRecordVisibility()
        {
            var result = FileModels.Any() ? Visibility.Visible : Visibility.Hidden;

            return result;
        }

        private Visibility GetListVisibility()
        {
            var result = FileModels.Any() ? Visibility.Visible : Visibility.Hidden;

            return result;
        }

        #endregion PrivateMethods

        #region PublicMethods

        public List<FileObject> GetFileObjects()
        {
            return FileModels.ConvertToFileObjects();
        }

        #endregion PublicMethods

        #region BindingProperties

        private ObservableCollection<FileModel> _bindingFileModels;

        public ObservableCollection<FileModel> BindingFileModels
        {
            get { return _bindingFileModels; }
            set
            {
                _bindingFileModels = value;
                OnPropertyChanged("BindingFileModels");
            }
        }

        private Visibility _zeroRecordVisibility;

        public Visibility ZeroRecordVisibility
        {
            get { return _zeroRecordVisibility; }
            set
            {
                _zeroRecordVisibility = value;
                OnPropertyChanged("ZeroRecordVisibility");
            }
        }

        private Visibility _notzeroRecordVisibility;

        public Visibility NotZeroRecordVisibility
        {
            get { return _notzeroRecordVisibility; }
            set
            {
                _notzeroRecordVisibility = value;
                OnPropertyChanged("NotZeroRecordVisibility");
            }
        }

        private Visibility _listVisibility;

        public Visibility ListVisibility
        {
            get { return _listVisibility; }
            set
            {
                _listVisibility = value;
                OnPropertyChanged("ListVisibility");
            }
        }

        private bool _hasFile;

        public bool HasFile
        {
            get { return _hasFile; }
            set
            {
                _hasFile = value;
                OnPropertyChanged("HasFile");
            }
        }

        public double PageHeight => 950 * 7.5 / 15.7; //415.605
        public double PageWidth => 800 * 10 / 10.7; //747.66

        #endregion BindingProperties
    }
}
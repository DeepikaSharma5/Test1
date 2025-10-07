using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using KIPFileDecryption.Models;
using Library;
using Library.Models;
using log4net;

namespace KIPFileDecryption.Helper
{
    public class InHouseAppHelper
    {
        private readonly string _root;
        public readonly string StoreFolder;
        private readonly string _sendFolder;
        private readonly string _receiveFolder;
        private readonly string _jobFileName;

        private static readonly ILog Log =
            LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public InHouseAppHelper(string apiBase)
        {
            var root = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\");
            _root = root;
            _sendFolder = Path.Combine(root, "KrypIT", "NewJobs");
            StoreFolder = Path.Combine(root, "KIP File Decryption", "ToBeDecrypted");
            _receiveFolder = Path.Combine(root, "KIP File Decryption", "JobStatus");
            _jobFileName = "releasetoflashguard_.tsk";
        }

        public void CheckAndCreateFolder()
        {
            string methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(string.Format("{0}+", methodName));
            CreateFolder(_root);
            CreateFolder(StoreFolder);
            CreateFolder(_sendFolder);
            CreateFolder(_receiveFolder);
            Log.Debug(string.Format("{0}+", methodName));
        }

        private void CreateFolder(string folderPath)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }

        public void CreateTextFileInSendFolder(int requestId, string destination, string userName)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            CheckAndCreateFolder();
            var filePath = Path.Combine(_sendFolder, _jobFileName);

            StringBuilder bld = new StringBuilder();
            bld.AppendLine(requestId.ToString());
            bld.AppendLine(destination);
            bld.AppendLine(userName);
            var clearFilePaths = FileHelper.GetFilePathsForInHouseApp(StoreFolder);
            foreach (var clearFilePath in clearFilePaths)
            {
                var fileName = Path.GetFileName(clearFilePath);
                bld.AppendLine(fileName);
            }

            File.WriteAllText(filePath, bld.ToString());
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }

        public bool CheckSendFolderEmpty()
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            CheckAndCreateFolder();
            var hasFile = Directory.EnumerateFileSystemEntries(_sendFolder).Any();

            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
            return !hasFile;
        }

        public void CleanStoreReceiveFolder()
        {
            CleanFolder(StoreFolder);
            CleanFolder(_receiveFolder);
        }

        private void CleanFolder(string folder)
        {
            string methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(string.Format("{0}+", methodName));
            if (Directory.Exists(folder))
            {
                DirectoryInfo di = new DirectoryInfo(folder);
                foreach (FileInfo file in di.EnumerateFiles())
                {
                    var reading = true;
                    while (reading)
                    {
                        try
                        {
                            file.Delete();
                            reading = false;
                        }
                        catch (Exception e)
                        {
                            reading = true;
                            Log.Error($"{methodName}: Error: {e.Message}");
                        }
                    }
                }
            }
            Log.Debug(string.Format("{0}-", methodName));
        }

        public string ReadStatusFile()
        {
            string methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(string.Format("{0}+", methodName));
            CheckAndCreateFolder();
            var hasStatusFile = false;

            Timer timer = new Timer(30000);
            timer.Elapsed += TimerElapsed;
            timer.Enabled = true;

            var running = true;
            while (running)
            {
                try
                {
                    var hasOneFile = Directory.EnumerateFileSystemEntries(_receiveFolder).Any();
                    if (!hasOneFile) continue;
                    hasStatusFile = true;
                    running = false;
                }
                catch (Exception e)
                {
                    running = true;
                    Log.Error($"{methodName}: Error: {e.Message}");
                }
            }
            timer.Enabled = false;

            void TimerElapsed(object sender, ElapsedEventArgs e)
            {
                running = false;
            }

            var result = "";
            var bld = new StringBuilder();
            if (hasStatusFile)
            {
                var reading = true;
                var tryCount = 0;
                while (reading && tryCount < 100)
                {
                    var files = Directory.GetFiles(_receiveFolder);
                    var file = files[0];
                    Log.Info($"Total {files.Length} files, process the first file in the folder");
                    try
                    {
                        using (StreamReader sr = new StreamReader(file, Encoding.Unicode))
                        {
                            string ln;

                            while ((ln = sr.ReadLine()) != null)
                            {
                                if (string.IsNullOrEmpty(ln)) continue;
                                bld.AppendLine(ln);
                                Log.Info($"{ln}");
                            }

                            result = bld.ToString();
                            reading = false;
                            sr.Close();
                        }
                        File.Delete(file);
                    }
                    catch (Exception e)
                    {
                        reading = true;
                        tryCount++;
                        Log.Info("Exception occurs when trying to read single status file, will try to read again");
                    }
                }
            }
            else
            {
                result = "";
            }

            Log.Debug(string.Format("{0}-", methodName));
            return result;
        }

        public static string GetFileStatusString(FileStatus fileStatus)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            string fs = "";
            switch (fileStatus)
            {
                case FileStatus.INPROGRESS:
                    fs = "IN PROGRESS";
                    break;

                default:
                    fs = fileStatus.ToString();
                    break;
            }

            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
            return fs;
        }

        public static FileStatus GetFileStatusEnum(string fileStatus)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            FileStatus fs;
            switch (fileStatus)
            {
                case "IN PROGRESS":
                    fs = FileStatus.INPROGRESS;
                    break;

                default:
                    fs = (FileStatus)Enum.Parse(typeof(JobStatus), fileStatus);
                    break;
            }

            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
            return fs;
        }

        public static JobStatusFile ProcessStatusString(string statusStr)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            string[] lines = statusStr.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            var jobStatus = new JobStatusFile
            {
                Title = lines[0],
                Description = lines[1]
            };
            if (jobStatus.Title != JobStatus.ERROR.ToString())
            {
                var fileList = new List<FileStatusFile>();
                for (int i = 2; i < lines.Length - 1; i += 3)
                {
                    fileList.Add(new FileStatusFile
                    {
                        FileName = lines[i],
                        StatusTitle = lines[i + 1],
                        Description = lines[i + 2]
                    });
                }
                jobStatus.FileStatuses = fileList;
            }

            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
            return jobStatus;
        }

        public List<string> CheckFilesExistingInFlashGuard(string flashGuardPath)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            var existingFilesList = new List<string>();
            var filePaths = Directory.GetFiles(StoreFolder);
            foreach (var filePath in filePaths)
            {
                var fileName = Path.GetFileName(filePath);
                var newFilePath = Path.Combine(flashGuardPath, fileName);
                if (File.Exists(newFilePath))
                {
                    existingFilesList.Add(fileName);
                }
            }

            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
            return existingFilesList;
        }

        public bool LocalVvipFilesExist(string requestCode)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            var localFolder = Path.Combine(Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\local"), requestCode);
            bool exist = false;
            if (Directory.Exists(localFolder))
            {
                if (Directory.GetFiles(localFolder).Length != 0)
                {
                    exist = true;
                }
            }

            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
            return exist;
        }

        public void MoveVvipFileFromLocalToStore(string requestCode)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(string.Format("{0}+", methodName));

            var localFolder = Path.Combine(Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\local"), requestCode);

            //copy to store folder
            var filePaths = Directory.GetFiles(localFolder);
            foreach (var filePath in filePaths)
            {
                var fileName = Path.GetFileName(filePath);
                var newFilePath = Path.Combine(StoreFolder, fileName);
                File.Copy(filePath, newFilePath);
            }
            Log.Debug(string.Format("{0}-", methodName));
        }

        public void UnzipSigZip(string zipPath)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            ZipFile.ExtractToDirectory(zipPath, StoreFolder);
            File.Delete(zipPath);
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }
    }
}
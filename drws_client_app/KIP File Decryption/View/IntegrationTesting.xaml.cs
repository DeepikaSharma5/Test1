using System;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using KIPFileDecryption.Data;
using KIPFileDecryption.Helper;
using KIPFileDecryption.Interface;
using KIPFileDecryption.Models;
using Library;
using Library.Models;
using log4net;
using Microsoft.Win32;

namespace KIPFileDecryption.View
{
    /// <summary>
    /// Interaction logic for IntegrationTesting.xaml
    /// </summary>
    public partial class IntegrationTesting : Page, INotifyPropertyChanged
    {
        public IntegrationTesting(IMainWindow mainWindow, MainWindow main)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");

            InitializeComponent();
            DataContext = this;
            var apiBase = ConfigurationManager.AppSettings["ApiBase"];
            _inHouseAppHelper = new InHouseAppHelper(apiBase);
            _mainWindow = mainWindow;
            _mainWindow = main;

            Log.Debug(methodName + "-");
        }

        #region PrivateProperties

        private static readonly ILog Log =
            LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        public event PropertyChangedEventHandler PropertyChanged;

        private readonly InHouseAppHelper _inHouseAppHelper;
        private const int RequestId = 162;
        private ClientRequest _request;
        private const Role Role = Library.Role.Requester;
        private readonly IMainWindow _mainWindow;
        private MainWindow _main;
        private readonly string _downloadFolder = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\Downloads");
        private static X509KeyUsageFlags _geCert = X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.DataEncipherment;
        private static X509KeyUsageFlags _nrCert = X509KeyUsageFlags.NonRepudiation;

        #endregion PrivateProperties

        #region EventMethods

        private async void IntegrationTesting_OnLoaded(object sender, RoutedEventArgs e)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            _mainWindow.BlurBackground();
            var progressBar = new IndeterminateProgressBar("Processing – Please do not close the application", _main);
            progressBar.Show();

            await LoadData();

            progressBar.Close();
            _mainWindow.CancelBlurBackground();
            Log.Debug(methodName + "-");
        }

        private async void TestAdButton_OnClick(object sender, RoutedEventArgs e)
        {
            //try
            //{
            //    GeCertStr = await ApiHelper.GetCert(new GetCert
            //    {
            //        UserId = SessionData.User.Id,
            //        CertType = CertType.GE.ToString()
            //    });
            //    OnPropertyChanged("GeCertStr");
            //    var geCert = CryptoHelper.GetGePublicCert(GeCertStr);
            //    foreach (X509Extension x509Ext in geCert.Extensions)
            //    {
            //        if (x509Ext.Oid.FriendlyName == "Key Usage")
            //        {
            //            X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;

            //            if (usageExt.KeyUsages == (_geCert))
            //            {
            //                GeCertType = "X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.DataEncipherment (30)";
            //                OnPropertyChanged("GeCertType");
            //            }
            //        }
            //    }

            //    NrCertStr = await ApiHelper.GetCert(new GetCert
            //    {
            //        UserId = SessionData.User.Id,
            //        CertType = CertType.NR.ToString()
            //    });
            //    OnPropertyChanged("NrCertStr");
            //    var nrCert = CryptoHelper.GetGePublicCert(NrCertStr);
            //    foreach (X509Extension x509Ext in nrCert.Extensions)
            //    {
            //        if (x509Ext.Oid.FriendlyName == "Key Usage")
            //        {
            //            X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;

            //            if (usageExt.KeyUsages == (_nrCert))
            //            {
            //                NrCertType = "X509KeyUsageFlags.NonRepudiation (40)";
            //                OnPropertyChanged("NrCertType");
            //            }
            //        }
            //    }
            //}
            //catch (Exception exception)
            //{
            //    DrwsMessageBox.Show(_main, "Error", $"{exception.Message}", MessageBoxButton.OK);
            //}
        }

        #endregion EventMethods

        #region PrivateMethods

        private async Task LoadData()
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            var getRequestByRequestId = await ApiHelper.GetRequestByRequestId(RequestId);
            _request = getRequestByRequestId.Item1;
            Log.Debug(methodName + "-");
        }

        private void OnPropertyChanged(string propertyName)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            Log.Debug(methodName + "+");
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            Log.Debug(methodName + "-");
        }

        #endregion PrivateMethods

        #region BindingProperties

        public string AdTestingResult { get; set; }
        public string PublicKey { get; set; }

        public string GeCertStr { get; set; }
        public string GeCertType { get; set; }
        public string NrCertStr { get; set; }
        public string NrCertType { get; set; }
        public int CertCount { get; set; }

        #endregion BindingProperties

        private void TestCertButton_OnClick(object sender, RoutedEventArgs e)
        {
            //var addFileDialog = new OpenFileDialog
            //{
            //    //Filter = "Office Files(*.docx;*.xlsx;*.pptx;*.pdf)|*.docx;*.xlsx;*.pptx;*.pdf",
            //    Multiselect = true
            //};
            //var maxFileSizeMB = 1;
            //int bufferChunkSize = maxFileSizeMB * (1024 * 1024);
            //const int READBUFFER_SIZE = 1024;
            //byte[] FSBuffer = new byte[READBUFFER_SIZE];

            //if (addFileDialog.ShowDialog() == true)
            //{
            //    var filePath = addFileDialog.FileName;

            //    //var fileContent = File.ReadAllBytes(filePath);

            //    FileInfo fi = new FileInfo(filePath);
            //    var fileSize = fi.Length;
            //    byte[] fileContent = new byte[fileSize];
            //    var destinationIndex = 0;
            //    using (FileStream sr = new FileStream(filePath, FileMode.Open))
            //    {
            //        using (BinaryReader br = new BinaryReader(sr))
            //        {
            //            int bytesRemaining = Convert.ToInt32(fileSize);
            //            int bytesRead = 0;
            //            bool notFinished = true;
            //            while (bytesRemaining > 0 && notFinished)
            //            {
            //                var newBytesSize = Math.Min(bytesRemaining, READBUFFER_SIZE);
            //                var newBytes = br.ReadBytes(newBytesSize);
            //                bytesRead += newBytesSize;
            //                bytesRemaining -= newBytesSize;
            //                if (bytesRead <= 0)
            //                {
            //                    notFinished = false;
            //                }
            //                Array.Copy(newBytes, 0, fileContent, destinationIndex, newBytesSize);
            //                destinationIndex += newBytesSize;
            //            }
            //        }
            //    }

            //    File.WriteAllBytes(@"C:\Users\treezy.zhou\Documents\DRWS Doc\TestingVideo\TestVideo.mp4", fileContent);


            //    //var byteLength = fileContent.Length;
            //    //var firstKeyLength = byteLength / 2;
            //    //var secondKeyLength = byteLength - firstKeyLength;
            //    //var firstKey = new byte[firstKeyLength];
            //    //var secondKey = new byte[secondKeyLength];
            //    //Array.Copy(fileContent, 0, firstKey, 0, firstKeyLength);
            //    //Array.Copy(fileContent, firstKeyLength, secondKey, 0, secondKeyLength);
            //    var symmetricKey = CryptoHelper.GenerateSymmetricKey();
            //    var iv = CryptoHelper.GenerateIv();
            //    //var encryptedFirstKey = CryptoHelper.EncryptFileContent(firstKey, symmetricKey, iv);
            //    //var encryptedSecondKey = CryptoHelper.EncryptFileContent(secondKey, symmetricKey, iv);
            //    var encryptedWholeKey = CryptoHelper.EncryptFileContent(fileContent, symmetricKey, iv);
            //}

            TestEncryption();
            TestDecryption();
        }


        static string pathToFile = @"C:\Users\treezy.zhou\Documents\DRWS Doc\TestingVideo\TestVideo.mp4";
        static string pathToEncFile = @"C:\Users\treezy.zhou\Documents\DRWS Doc\TestingVideo\enc.txt";
        static string pathToDecFile = @"C:\Users\treezy.zhou\Documents\DRWS Doc\TestingVideo\dec.mp4";

        static void TestEncryption()
        {
            // Secure random generate File Key (32 bytes) and IV (16 bytes)
            byte[] fileKey = new byte[32];
            byte[] initVec = new byte[16];
            RNGCryptoServiceProvider rngCsp = new RNGCryptoServiceProvider();
            rngCsp.GetBytes(fileKey);
            rngCsp.GetBytes(initVec);

            FileStream fsIn = new FileStream(pathToFile, FileMode.Open);

            // AES 256 CBC Encrypt file content with File Key
            AesManaged aesManEnc = new AesManaged();
            aesManEnc.KeySize = 256;
            aesManEnc.Key = fileKey;
            aesManEnc.IV = initVec;
            aesManEnc.Mode = CipherMode.CBC;
            aesManEnc.Padding = PaddingMode.PKCS7;

            byte[] readBuffer = new byte[16384];
            FileStream fsOut = new FileStream(pathToEncFile, FileMode.Create);
            fsOut.Write(fileKey, 0, fileKey.Length); // Write file key
            fsOut.Write(initVec, 0, initVec.Length); // Write IV

            using (CryptoStream csEncrypt = new CryptoStream(fsIn, aesManEnc.CreateEncryptor(), CryptoStreamMode.Read))
            {
                int read;
                while ((read = csEncrypt.Read(readBuffer, 0, readBuffer.Length)) > 0)
                {
                    fsOut.Write(readBuffer, 0, read);
                }
            }

            fsIn.Close();
            fsOut.Close();

            Console.WriteLine("Enc");
            return;
        }

        static void TestDecryption()
        {
            // Read from Encrypted File:
            // - File Key (32 bytes)
            // - IV (16 bytes)
            byte[] readFileKey = new byte[32];
            byte[] readInitVec = new byte[16];

            FileStream fsIn = new FileStream(pathToEncFile, FileMode.Open);
            fsIn.Read(readFileKey, 0, readFileKey.Length);
            fsIn.Read(readInitVec, 0, readInitVec.Length);

            // AES 256 CBC Decrypt file content with File Key
            AesManaged aesManDec = new AesManaged();
            aesManDec.KeySize = 256;
            aesManDec.Key = new byte[32];
            aesManDec.Key = readFileKey;
            aesManDec.IV = new byte[16];
            aesManDec.IV = readInitVec;
            aesManDec.Mode = CipherMode.CBC;
            aesManDec.Padding = PaddingMode.PKCS7;

            int read;
            byte[] readBuffer = new byte[16384];
            FileStream fsOut = new FileStream(pathToDecFile, FileMode.Create);

            using (CryptoStream csDecrypt = new CryptoStream(fsIn, aesManDec.CreateDecryptor(), CryptoStreamMode.Read))
            {
                while ((read = csDecrypt.Read(readBuffer, 0, readBuffer.Length)) > 0)
                {
                    fsOut.Write(readBuffer, 0, read);
                }
            }

            fsOut.Close();
            fsIn.Close();

            Console.WriteLine("Dec");
            return;
        }
    }
}
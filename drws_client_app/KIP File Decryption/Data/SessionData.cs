using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using KIPFileDecryption.Helper;
using KIPFileDecryption.Models;
using KIPFileDecryption.View;
using Library;
using Library.Models;

namespace KIPFileDecryption.Data
{
    public static class SessionData
    {
        public static MainWindow MainWindow { get; set; }
        public static User User { get; set; }
        public static Token Token { get; set; }
        public static AppSettingData AppSettingData { get; set; }
        public static Network Network { get; set; }
        public static string SessionKey { get; set; }
        public static MappingDetails MappingDetails { get; set; }
        private static DispatcherTimer SessionTimer { get; set; }
        private static DispatcherTimer TokenTimer { get; set; }

        public const string NetWorkErrorMsg = "Error connecting to server. Please try again later. If problem persists, please contact SMC support.";

        public const string UploadFilesErrorMsg = "Error uploading files. Your request will not be saved. Please try again later. If problem persists, please contact SMC support.";

        public const string DownloadFilesErrorMsg = "Error encountered during file download. Please try again later. If problem persists, please contact SMC support.";

        public const string InvalidCardPinErrorMsg = "You have entered an incorrect PIN.";

        public const string CloseFileMsg = "One or more of the selected file(s) are currently open. Please close the file(s) and try again.";

        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        //Network related error
        public const string NetworkError = "NE0001";
        //Session related error
        public const string SessionInvalidError = "SE0001";
        //File related error
        public const string AddMetaDataError = "FE0001";
        public const string UploadChunkError = "FE0002";
        public const string UploadHashError = "FE0003";
        public const string MergeFileError = "FE0004";
        public const string FileNotExist = "FE0005";
        public const string DownloadFileError = "FE0006";
        public const string FileIntegrityError = "FE0007";
        //Request related error
        public const string ApproveRequestError = "RE0001";
        //Cert related error
        public const string GetGeCertError = "CE0001";
        public const string GetASCertError = "CE0002";
        //Encrypt & Decrypt related error
        public const string GESignEncryptError = "ED0001";
        public const string ASSignEncryptError = "ED0002";
        public const string Sig1SignEncryptError = "ED0003";
        public const string Sig2SignEncryptError = "ED0004";
        public const string DecryptFileError = "ED0005";
        private static void SessionTimer_Tick(object sender, EventArgs e)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            StopSessionTimer();
            MainWindow?.BlurBackground();
            var reconnectionMessageBox = new ReconnectionMessageBox(MainWindow, false, "");
            reconnectionMessageBox.Show();
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }

        public static void SessionTimerStart()
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            SessionTimer = new DispatcherTimer();
            SessionTimer.Interval = TimeSpan.FromSeconds(1800);
            SessionTimer.Tick += SessionTimer_Tick;
            SessionTimer.Start();
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }

        public static void ResetSessionTimer()
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            try
            {
                SessionTimer.Interval = TimeSpan.FromSeconds(1800);
            }
            catch(Exception e)
            {
                Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e));
            }
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }

        public static void StopSessionTimer()
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            SessionTimer.Stop();
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }

        public static void TokenTimerStart()
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            TokenTimer = new DispatcherTimer();
            TokenTimer.Interval = TimeSpan.FromSeconds(Token.expires_in);
            TokenTimer.Tick += TokenTimer_Tick;
            TokenTimer.Start();
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }

        private static async void TokenTimer_Tick(object sender, EventArgs e)
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            var newTokenResult = await ApiHelper.GetTokenAsync();
            Token = newTokenResult.Item1;
            ResetTokenTimer();
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }

        public static void ResetTokenTimer()
        {
            Log.Debug(string.Format("{0}+", new StackTrace().GetFrame(0).GetMethod().Name));
            TokenTimer.Interval = TimeSpan.FromSeconds(Token.expires_in);
            Log.Debug(string.Format("{0}-", new StackTrace().GetFrame(0).GetMethod().Name));
        }
    }
}
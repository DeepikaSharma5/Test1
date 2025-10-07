using Library.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography.X509Certificates;


namespace Library
{
    public static class FileHelper
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private const string KeyIvFileName = "KeyIv.txt";

        public static Tuple<bool, string> SignEncryptFiles(List<FileObject> fileList, string zipName, string folderPath, string cert, bool hasSign, string userPin, bool manualPinInput, int encryption)
        {
            var tempFolderPath = Path.Combine(folderPath, "temp");
            CreateTempFolder(tempFolderPath);
            var symmetricKey = CryptoHelper.GenerateSymmetricKey();
            var iv = CryptoHelper.GenerateIv();
            byte[] encryptedKey = null;
            if (encryption == 1)
            {
                encryptedKey = EncryptKeyOAEP(symmetricKey, cert);
            }
            else {
                encryptedKey = EncryptKey(symmetricKey, cert);
            }

            CreateKeyIvFile(folderPath, encryptedKey, iv);

            foreach (var file in fileList)
            {
                if (hasSign)
                {
                    var signaturePath = Path.Combine(tempFolderPath, $"{file.Name}{file.Type}.sig1");
                    var signResult = SignFile(file.PathAndName, signaturePath, userPin, manualPinInput);
                    if (!signResult.Item1)
                    {
                        return new Tuple<bool, string>(false, signResult.Item2);
                    }
                }
                var destinationFilePath = Path.Combine(tempFolderPath, $"{file.Name}{file.Type}.txt");
                EncryptFile(file.PathAndName, destinationFilePath, symmetricKey, iv);
            }

            var zipPath = Path.Combine(folderPath, zipName);
            var zipSourcePath = Path.Combine(folderPath, "temp");
            ZipFiles(zipPath, zipSourcePath);

            return new Tuple<bool, string>(true, "Success");
        }

        public static Tuple<bool, string> VvipSignEncryptFiles(List<FileObject> fileList, string zipName, string folderPath, string asCert, string userPin, bool manualPinInput, int fileSize)
        {
            var tempFolderPath = Path.Combine(folderPath, "temp");
            var tempSigFolderPath = Path.Combine(folderPath, "tempSig");
            CreateTempFolder(tempFolderPath);
            CreateTempFolder(tempSigFolderPath);
            var symmetricKey = CryptoHelper.GenerateSymmetricKey();
            var iv = CryptoHelper.GenerateIv();
            var encryptedKey = EncryptKey(symmetricKey, asCert);

            CreateKeyIvFile(folderPath, encryptedKey, iv);

            foreach (var file in fileList)
            {
                //sign all files
                var signaturePath = Path.Combine(tempFolderPath, $"{file.Name}{file.Type}.sig1");
                var sigPathTwo = Path.Combine(tempSigFolderPath, $"{file.Name}{file.Type}.sig1");
                var signResult = SignFile(file.PathAndName, signaturePath, userPin, manualPinInput);
                if (!signResult.Item1)
                {
                    return new Tuple<bool, string>(false, signResult.Item2);
                }
                File.Copy(signaturePath, sigPathTwo);

                //encrypt small file
                if (file.Size < fileSize)
                {
                    var destinationFilePath = Path.Combine(tempFolderPath, $"{file.Name}{file.Type}.txt");
                    EncryptFile(file.PathAndName, destinationFilePath, symmetricKey, iv);
                }
            }
            var zipPath = Path.Combine(folderPath, zipName);
            ZipFiles(zipPath, tempFolderPath);

            //zip only sig files
            var sigZipPath = Path.Combine(folderPath, zipName + "sig");
            ZipFiles(sigZipPath, tempSigFolderPath);
            return new Tuple<bool, string>(true, "Success");
        }

        public static void VvipMoveFilesToLocalFolder(List<FileObject> fileList, string requestCode)
        {
            var localFolder = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\local");
            var destFolder = Path.Combine(localFolder, requestCode);
            CreateTempFolder(localFolder);
            CreateTempFolder(destFolder);

            foreach (var file in fileList)
            {
                //Move files to local folder
                var destFilePath = Path.Combine(destFolder, $"{file.Name}{file.Type}");
                File.Copy(file.PathAndName, destFilePath);
            }
        }

        private static byte[] EncryptKey(byte[] symmetricKey, string cert)
        {
            var publicCert = CryptoHelper.GetGePublicCert(cert);
            var encryptedKey = CryptoHelper.EncryptSymmetricKey(publicCert, symmetricKey);

            return encryptedKey;
        }
        private static byte[] EncryptKeyOAEP(byte[] symmetricKey, string cert)
        {
            var publicCert = CryptoHelper.GetGePublicCert(cert);
            var encryptedKey = CryptoHelper.EncryptSymmetricKeyOAEP(publicCert, symmetricKey);

            return encryptedKey;
        }

        private static void CreateKeyIvFile(string folderPath, byte[] encryptedKey, byte[] iv)
        {
            var keyIv = new KeyIv
            {
                Key = encryptedKey,
                Iv = iv
            };
            var keyIvStr = JsonConvert.SerializeObject(keyIv);
            var keyIvPath = Path.Combine(folderPath, "temp", KeyIvFileName);

            using (var sw = new StreamWriter(keyIvPath, false))
            {
                sw.WriteLine(keyIvStr);
                sw.Close();
            }
        }
        private static Tuple<bool, string> SignFile(string filePath, string destinationPath, string userPin, bool manualPinInput)
        {
            bool success;
            PkiResult signature;
            string msg;

            using (FileStream fsIn = new FileStream(filePath, FileMode.Open))
            {
                var signatureResult = CryptoHelper.SignWithAoCertStream(fsIn, userPin, manualPinInput);
                signature = signatureResult.Item1;
                //fsIn.Seek(0, SeekOrigin.Begin);
                //bool signatureValid = CryptoHelper.VerifySignature(fsIn, signatureResult.Item2, signature.Data);
                if (signature.HasError)
                {
                    success = false;
                    msg = signature.ErrorMessage;
                }
                //else if (!signatureValid)
                //{
                //    success = false;
                //    msg = "Signature Invalid";
                //}
                else
                {
                    File.WriteAllBytes(destinationPath, signature.Data);
                    success = true;
                    msg = "Success";
                }
            }
            return new Tuple<bool, string>(success, msg);
        }
        public static void EncryptFile(string filePath, string destinationFilePath, byte[] symmetricKey, byte[] iv)
        {
            CryptoHelper.EncryptFileContentByChunks(filePath, destinationFilePath, symmetricKey, iv);
        }

        public static void ZipFiles(string zipPath, string sourcePath)
        {
            if (File.Exists(zipPath))
            {
                File.Delete(zipPath);
            }
            ZipFile.CreateFromDirectory(sourcePath, zipPath);
        }

        public static Tuple<bool, string> DecryptFiles(string folderPath, string zipFilePath, string userPin, bool manualPinInput)
        {
            var zipFilesFolder = Path.Combine(folderPath, "temp");
            UnzipFiles(zipFilesFolder, zipFilePath);

            var keyIvPath = Path.Combine(zipFilesFolder, KeyIvFileName);
            var keyIv = RetrieveKeyIv(keyIvPath);

            var symmetricKey = DecryptKey(keyIv.Key, userPin, manualPinInput);

            if (symmetricKey.HasError)
            {
                Log.Info(string.Format(" Method: {0} - Msg: Decrypt symmetric key has error.", new StackTrace().GetFrame(0).GetMethod().Name));
                return new Tuple<bool, string>(false, symmetricKey.ErrorMessage);
            }

            var filePaths = GetFilePathsWithoutSig(zipFilesFolder);
            var decryptedFilesFolder = Path.Combine(folderPath, "unzip");
            CreateTempFolder(decryptedFilesFolder);
            foreach (var filePath in filePaths)
            {
                var fileName = Path.GetFileNameWithoutExtension(filePath);
                if (fileName == null)
                {
                    return new Tuple<bool, string>(false, "Fail");
                }
                var destinationFilePath = Path.Combine(decryptedFilesFolder, fileName);
                DecryptFile(filePath, destinationFilePath, symmetricKey.Data, keyIv.Iv);
            }

            return new Tuple<bool, string>(true, "Success");
        }

        public static Tuple<bool, string> DecryptFilesForInHouseApp(string folderPath, string zipFilePath, string userPin, bool manualPinInput)
        {
            var zipFilesFolder = Path.Combine(folderPath, "temp");
            UnzipFiles(zipFilesFolder, zipFilePath);

            var keyIvPath = Path.Combine(zipFilesFolder, KeyIvFileName);
            var keyIv = RetrieveKeyIv(keyIvPath);

            var symmetricKey = DecryptKey(keyIv.Key, userPin, manualPinInput);
            if (symmetricKey.HasError)
            {
                Log.Info("Method: DecryptFilesForInHouseApp - Msg: Decrypt symmetric key fails");
                return new Tuple<bool, string>(false, symmetricKey.ErrorMessage);
            }

            var filePaths = GetFilePathsWithoutSig(zipFilesFolder);
            foreach (var filePath in filePaths)
            {
                var fileName = Path.GetFileNameWithoutExtension(filePath);
                if (fileName == null)
                {
                    Log.Info("Method: DecryptFilesForInHouseApp - Msg: Empty file name");
                    return new Tuple<bool, string>(false, "Fail");
                }
                var destinationFilePath = Path.Combine(folderPath, fileName);
                DecryptFile(filePath, destinationFilePath, symmetricKey.Data, keyIv.Iv);
            }

            var sigPaths = GetSigFilePaths(zipFilesFolder);
            foreach (var sigPath in sigPaths)
            {
                var sigName = Path.GetFileName(sigPath);
                if (sigName == null)
                {
                    Log.Info("Method: DecryptFilesForInHouseApp - Msg: Empty sig name");
                    return new Tuple<bool, string>(false, "Fail");
                }
                var destSigName = Path.Combine(folderPath, sigName);
                File.Copy(sigPath, destSigName, true);
            }
            DeleteTempFolder(zipFilesFolder);
            File.Delete(zipFilePath);

            return new Tuple<bool, string>(true, "Success");
        }

        public static void UnzipFiles(string zipFilesFolder, string zipFilePath)
        {
            if (Directory.Exists(zipFilesFolder))
            {
                DirectoryInfo di = new DirectoryInfo(zipFilesFolder);
                foreach (FileInfo file in di.EnumerateFiles())
                {
                    file.Delete();
                }
            }
            Directory.CreateDirectory(zipFilesFolder);
            ZipFile.ExtractToDirectory(zipFilePath, zipFilesFolder);
        }

        public static KeyIv RetrieveKeyIv(string keyIvPath)
        {
            var keyIvContent = File.ReadAllText(keyIvPath);
            var keyIv = JsonConvert.DeserializeObject<KeyIv>(keyIvContent);

            return keyIv;
        }

        private static PkiResult DecryptKey(byte[] encryptedKey, string userPin, bool manualPinInput)
        {
            var decryptedKey = CryptoHelper.DecryptSymmetricKey(encryptedKey, userPin, manualPinInput);

            return decryptedKey;
        }

        public static List<string> GetFilePathsWithoutSig(string zipFilesFolder)
        {
            var result = new List<string>();
            var fileNames = Directory.GetFiles(zipFilesFolder);
            var folderContainsFileWithNoSigExtension = FolderContainsFileWithNoSigExtension(fileNames);
            foreach (var fileName in fileNames)
            {
                var extension = Path.GetExtension(fileName);
                if (extension.Contains(".sig"))
                {
                    if (folderContainsFileWithNoSigExtension)
                    {
                        continue;
                    }

                    var firstIndex = fileName.IndexOf(".sig", StringComparison.Ordinal);
                    var lastIndex = fileName.LastIndexOf(".sig", StringComparison.Ordinal);
                    if (firstIndex == lastIndex && Path.GetFileName(fileName) != KeyIvFileName)
                    {
                        result.Add(fileName);
                    }
                }
                else
                {
                    if (Path.GetFileName(fileName) != KeyIvFileName)
                    {
                        result.Add(fileName);
                    }
                }
            }
            //foreach (var fileName in fileNames)
            //{
            //    if (Path.GetFileName(fileName) != KeyIvFileName && !fileName.Contains(".sig"))
            //    {
            //        Log.Info($"Get file path without sig: {fileName}");
            //        result.Add(fileName);
            //    }
            //}

            return result;
        }

        private static bool FolderContainsFileWithNoSigExtension(string[] fileNames)
        {
            var result = false;
            foreach (var fileName in fileNames)
            {
                var extension = Path.GetExtension(fileName) ?? "";
                if (Path.GetFileName(fileName) != KeyIvFileName && !extension.Contains(".sig"))
                {
                    result = true;
                    break;
                }
            }

            return result;
        }

        private static List<string> GetSigFilePaths(string zipFilesFolder)
        {
            var result = new List<string>();
            var fileNames = Directory.GetFiles(zipFilesFolder);

            var folderContainsFileWithNoSigExtension = FolderContainsFileWithNoSigExtension(fileNames);
            foreach (var fileName in fileNames)
            {
                var extension = Path.GetExtension(fileName);
                if (extension.Contains(".sig"))
                {
                    if (folderContainsFileWithNoSigExtension)
                    {
                        result.Add(fileName);
                    }
                    else
                    {
                        var firstIndex = fileName.IndexOf(".sig", StringComparison.Ordinal);
                        var lastIndex = fileName.LastIndexOf(".sig", StringComparison.Ordinal);
                        if (firstIndex != lastIndex && Path.GetFileName(fileName) != KeyIvFileName)
                        {
                            result.Add(fileName);
                        }
                    }
                }
            }

            //foreach (var fileName in fileNames)
            //{
                
            //    if (fileName.Contains(".sig"))
            //    {
            //        Log.Info($"Get sig file path: {fileName}");
            //        result.Add(fileName);
            //    }
            //}

            return result;
        }

        public static List<string> GetFilePathsForInHouseApp(string storeFolder)
        {
            var result = new List<string>();
            var fileNames = Directory.GetFiles(storeFolder);

            var folderContainsFileWithNoSigExtension = FolderContainsFileWithNoSigExtension(fileNames);
            foreach (var fileName in fileNames)
            {
                var extension = Path.GetExtension(fileName);
                if (extension.Contains(".sig"))
                {
                    if (folderContainsFileWithNoSigExtension)
                    {
                        continue;
                    }

                    var firstIndex = fileName.IndexOf(".sig", StringComparison.Ordinal);
                    var lastIndex = fileName.LastIndexOf(".sig", StringComparison.Ordinal);
                    if (firstIndex == lastIndex && Path.GetFileName(fileName) != KeyIvFileName)
                    {
                        result.Add(fileName);
                    }
                }
                else
                {
                    if (Path.GetFileName(fileName) != KeyIvFileName)
                    {
                        result.Add(fileName);
                    }
                }
            }

            //foreach (var fileName in fileNames)
            //{
            //    if (!fileName.Contains(".sig"))
            //    {
            //        result.Add(fileName);
            //    }
            //}

            return result;
        }

        public static void DecryptFile(string filePath, string destinationFilePath, byte[] symmetricKey, byte[] iv)
        {
            CryptoHelper.DecryptFileContentByChunks(filePath, destinationFilePath, symmetricKey, iv);
        }

        public static void DeleteTempFolder(string tempFolder)
        {
            if (Directory.Exists(tempFolder))
            {
                Directory.Delete(tempFolder, true);
            }
        }

        public static void CopyFilesToSelectedFolder(string selectedFolder, string sourceFolder)
        {
            CreateTempFolder(selectedFolder);
            var filePaths = GetFilePathsWithoutSig(sourceFolder);
            foreach (var filePath in filePaths)
            {
                var fileName = Path.GetFileName(filePath);
                if (fileName == null)
                {
                    Log.Info("Method: CopyFilesToSelectedFolder - Msg: Filename is null");
                    return;
                }
                var destFileName = Path.Combine(selectedFolder, fileName);
                File.Copy(filePath, destFileName, true);
            }
            DeleteTempFolder(sourceFolder);
        }

        public static List<FileObject> GetFileObjectsFromFolder(string folderPath)
        {
            var result = new List<FileObject>();
            var filePaths = Directory.GetFiles(folderPath);

            var folderContainsFileWithNoSigExtension = FolderContainsFileWithNoSigExtension(filePaths);
            foreach (var fileName in filePaths)
            {
                var extension = Path.GetExtension(fileName);
                if (extension.Contains(".sig"))
                {
                    if (folderContainsFileWithNoSigExtension)
                    {
                        continue;
                    }

                    var firstIndex = fileName.IndexOf(".sig", StringComparison.Ordinal);
                    var lastIndex = fileName.LastIndexOf(".sig", StringComparison.Ordinal);
                    if (firstIndex == lastIndex && Path.GetFileName(fileName) != KeyIvFileName)
                    {
                        result.Add(new FileObject
                        {
                            Name = Path.GetFileNameWithoutExtension(fileName),
                            Type = Path.GetExtension(fileName),
                            PathAndName = fileName
                        });
                    }
                }
                else
                {
                    if (Path.GetFileName(fileName) != KeyIvFileName)
                    {
                        result.Add(new FileObject
                        {
                            Name = Path.GetFileNameWithoutExtension(fileName),
                            Type = Path.GetExtension(fileName),
                            PathAndName = fileName
                        });
                    }
                }
            }

            //foreach (var filePath in filePaths)
            //{
            //    if (Path.GetFileName(filePath) != KeyIvFileName && !filePath.Contains(".sig"))
            //    {
            //        result.Add(new FileObject
            //        {
            //            Name = Path.GetFileNameWithoutExtension(filePath),
            //            Type = Path.GetExtension(filePath),
            //            PathAndName = filePath
            //        });
            //    }
            //}

            return result;
        }

        public static bool MergeFiles(List<string> tempFiles, string hashCheck, HashAlgoEnum hashAlgoEnum = HashAlgoEnum.MD5)
        {
            string baseFileName = "";
            foreach (string filePart in tempFiles)
            {
                baseFileName = UtilsHelper.MergeFile(filePart);
                File.Delete(filePart);
            }
            string hash = UtilsHelper.GetFileHash(baseFileName, hashAlgoEnum);
            bool result = hash.Equals(hashCheck);

            return result;
        }

        public static Tuple<string, string> GetFileExtensionAndName(string fullName)
        {
            var indexOfDot = fullName.LastIndexOf(".", StringComparison.Ordinal);
            string name;
            string ext;
            if (indexOfDot == -1)
            {
                name = fullName;
                ext = "";
            }
            else
            {
                name = fullName.Substring(0, indexOfDot);
                ext = fullName.Substring(indexOfDot, fullName.Length - indexOfDot);
            }

            return new Tuple<string, string>(name, ext);
        }

        public static void CreateTempFolder(string tempFolderPath)
        {
            if (!Directory.Exists(tempFolderPath))
            {
                Directory.CreateDirectory(tempFolderPath);
            }
        }

        //put file into Files/ReqCode folder in AS
        public static void CopyFileToSelectedFolder(string selectedFolder, string filePath)
        {
            CreateTempFolder(selectedFolder);
            var fileName = Path.GetFileName(filePath);
            if (fileName == null)
            {
                Log.Info("Method: CopyFileToSelectedFolder - Msg: Filename is null");
                return;
            }
            var destFileName = Path.Combine(selectedFolder, fileName);
            File.Copy(filePath, destFileName, true);
        }

        public static bool CheckFilesIntegrity(string folderPath, List<MetaData> metaDatas)
        {
            var result = true;
            var filePaths = Directory.GetFiles(folderPath);
            var fileNames = filePaths.Select(Path.GetFileName).ToList();
            foreach (var metaData in metaDatas)
            {
                if (!fileNames.Contains(metaData.Name))
                {
                    Log.Info($"Method: CheckFilesIntegrity - Msg: Downloading files don't contain this file name from DB: {metaData.Name}");
                    return false;
                }
            }

            foreach (var filePath in filePaths)
            {
                //Change to MD5 for bckwards compatibility
                var downloadHash = UtilsHelper.GetFileHash(filePath, HashAlgoEnum.SHA256);
                var downloadHashMd5 = UtilsHelper.GetFileHash(filePath, HashAlgoEnum.MD5);
                var fileName = Path.GetFileName(filePath);
                var originalMd5Hash = metaDatas.Where(x => x.Name == fileName).Select(x => x.FileHash).First();
                var originalSha256Hash = metaDatas.Where(x => x.Name == fileName).Select(x => x.NewFileHash).First();
                if (downloadHash != originalSha256Hash && downloadHashMd5 != originalMd5Hash)
                {
                    result = false;
                    Log.Info("Method: CheckFilesIntegrity - Msg: File hash not matched");
                    break;
                }
            }

            return result;
        }
    }
}
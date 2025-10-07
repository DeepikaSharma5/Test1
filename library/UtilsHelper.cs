using Library.Factory;
using Library.Interface;
using Library.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Library
{
    public static class UtilsHelper
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        /// <summary>
        /// Split = get number of files
        /// .. Name = original name + ".part_N.X" (N = file part number, X = total files)
        /// </summary>
        /// <returns></returns>
        public static bool SplitFile(Utils ut)
        {
            string BaseFileName = Path.GetFileName(ut.FileName);

            int BufferChunkSize = ut.MaxFileSizeMB * (1024 * 1024);

            const int READBUFFER_SIZE = 1024;

            byte[] FSBuffer = new byte[READBUFFER_SIZE];

            using (FileStream FS = new FileStream(ut.FileName, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                int TotalFileParts = 0;
                if (FS.Length < BufferChunkSize)
                {
                    TotalFileParts = 1;
                }
                else
                {
                    float PreciseFileParts = (FS.Length / (float)BufferChunkSize);
                    TotalFileParts = (int)Math.Ceiling(PreciseFileParts);
                }

                int FilePartCount = 0;
                while (FS.Position < FS.Length)
                {
                    //Getting file chunk
                    string FilePartName = string.Format("{0}.part_{1}.{2}", BaseFileName, (FilePartCount + 1).ToString(), TotalFileParts.ToString());

                    //Save to temp folder
                    FilePartName = Path.Combine(ut.TempFolder, FilePartName);
                    //Add chunk to list
                    ut.FileParts.Add(FilePartName);

                    using (FileStream FilePart = new FileStream(FilePartName, FileMode.Create))
                    {
                        int bytesRemaining = BufferChunkSize;
                        int bytesRead = 0;
                        while (bytesRemaining > 0 && (bytesRead = FS.Read(FSBuffer, 0, Math.Min(bytesRemaining, READBUFFER_SIZE))) > 0)
                        {
                            FilePart.Write(FSBuffer, 0, bytesRead);
                            bytesRemaining -= bytesRead;
                        }
                    }
                    FilePartCount++;
                }

                bool result = FilePartCount > 0;

                return result;
            }
        }

        /// <summary>
        /// original name + ".part_N.X" (N = file part number, X = total files)
        /// Objective = enumerate files in folder, look for all matching parts of split file. If found, merge and return true.
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns></returns>
        public static string MergeFile(string fileName)
        {
            // parse out the different tokens from the filename according to the convention
            string partToken = ".part_";
            string baseFileName = fileName.Substring(0, fileName.IndexOf(partToken));
            string trailingTokens = fileName.Substring(fileName.IndexOf(partToken) + partToken.Length);
            int.TryParse(trailingTokens.Substring(0, trailingTokens.IndexOf(".")), out int FileIndex);
            int.TryParse(trailingTokens.Substring(trailingTokens.IndexOf(".") + 1), out int FileCount);

            // get a list of all file parts in the temp folder
            string Searchpattern = Path.GetFileName(baseFileName) + partToken + "*";
            string[] FilesList = Directory.GetFiles(Path.GetDirectoryName(fileName), Searchpattern);

            // only proceed if we have received all the file chunks
            if (FilesList.Count() == FileCount && !MergeFileHelper.Instance.InUse(baseFileName))
            {
                MergeFileHelper.Instance.AddFile(baseFileName);
                if (File.Exists(baseFileName))
                    File.Delete(baseFileName);

                // add each file located to a list so we can get them into
                // the correct order for rebuilding the file
                List<SortedFile> MergeList = new List<SortedFile>();
                foreach (string File in FilesList)
                {
                    SortedFile sFile = new SortedFile
                    {
                        FileName = File
                    };
                    baseFileName = File.Substring(0, File.IndexOf(partToken));
                    trailingTokens = File.Substring(File.IndexOf(partToken) + partToken.Length);
                    int.TryParse(trailingTokens.Substring(0, trailingTokens.IndexOf(".")), out FileIndex);
                    sFile.FileOrder = FileIndex;
                    MergeList.Add(sFile);
                }

                // sort by the file-part number to ensure we merge back in the correct order
                List<SortedFile> MergeOrder = MergeList.OrderBy(s => s.FileOrder).ToList();
                using (FileStream FS = new FileStream(baseFileName, FileMode.Create))
                {
                    // merge each file chunk back into one contiguous file stream
                    foreach (SortedFile chunk in MergeOrder)
                    {
                        try
                        {
                            using (FileStream fileChunk = new FileStream(chunk.FileName, FileMode.Open))
                            {
                                fileChunk.CopyTo(FS);
                            }
                        }
                        catch (Exception ex)
                        {
                            log.Error($"{new StackTrace().GetFrame(0).GetMethod().Name}: {ex.Message}");
                        }
                    }
                }

                // unlock the file from singleton
                MergeFileHelper.Instance.RemoveFile(baseFileName);

                foreach (string file in FilesList)
                {
                    File.Delete(file);
                }
            }

            return baseFileName;
        }

        public static string GetFileHash(string fileName, HashAlgoEnum hashAlgoEnum = HashAlgoEnum.MD5)
        {
            using (FileStream file = File.OpenRead(fileName))
            {
                var hashAlgorithmFactory = new HashAlgorithmFactory();
                IHashAlgorithm hashAlgorithemClass = hashAlgorithmFactory.GetHashAlgorithm(hashAlgoEnum);
                return ProcessFileHash(hashAlgorithemClass.GetHash(file));
            }
        }

        private static string ProcessFileHash(byte[] hashBytes) 
        {
            return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
        }
    }
}
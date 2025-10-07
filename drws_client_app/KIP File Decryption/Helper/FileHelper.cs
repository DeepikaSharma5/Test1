using DRWS.Windows.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace DRWS.Windows.Helper
{
    internal class FileHelper
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        /// <summary>
        /// Deletes all files in a directory and deletes the directory
        /// </summary>
        /// <param name="dir">String value of the path of the directory</param>
        public void Delete(string dir)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            foreach (string s in GetAllFiles(dir))
            {
                System.IO.File.Delete(s);
            }
            Directory.Delete(dir);

            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        /// <summary>
        /// Gets all files in a directory as a list of strings
        /// </summary>
        /// <param name="dir">String value of path of the directory</param>
        /// <returns>Returns a list of string of the path of files in a directory</returns>
        public List<string> GetAllFiles(string dir)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            List<string> files = new List<string>(Directory.GetFiles(dir));

            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");

            return files;
        }

        /// <summary>
        /// Creates a directory in the downloads folder for files that have been decrypted
        /// </summary>
        /// <param name="json">FileModel containing the AES encrypted files and RSA encrypted AES password</param>
        /// <param name="selectedFile">The name of the selected file to check if there is a selection</param>
        /// <param name="dir">String value of path of directory</param>
        public void CreateDir(FileModel json, string selectedFile, string dir/*, List<string> displayList*/)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            if (!string.IsNullOrWhiteSpace(selectedFile))
            {
                Directory.CreateDirectory(dir);
                foreach (FileData fd in json.Files)
                {
                    byte[] content = fd.FileContent;
                    using (FileStream fs = System.IO.File.Create(Path.Combine(dir, fd.FileName)))
                    {
                        fs.Write(content, 0, content.Length);
                    }
                    System.IO.File.WriteAllText(Path.Combine(dir, fd.FileName + ".txt"), fd.Description);
                }
            }

            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        /// <summary>
        /// Gets a list of file names from a directory and add them to a list
        /// </summary>
        /// <param name="dir">Path of directory</param>
        /// <param name="displayList">A list of string that the names will be added to</param>
        public void ReadFromDir(string dir, List<string> displayList)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            string[] fileEntries = Directory.GetFiles(dir);
            foreach (string fileName in fileEntries)
            {
                displayList.Add(Path.GetFileName(fileName));
            }

            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");
        }

        ///// <summary>
        ///// Converts a string to byte array
        ///// </summary>
        ///// <param name="hex">String value of byte array that was converted to a hex string</param>
        ///// <returns>Returns a byte array of Hex string.</returns>

        /// <summary>
        /// Display strings that are too long into xxxx...
        /// </summary>
        /// <param name="value">String value of text</param>
        /// <param name="maxLength">Maximum number of characters allowed. Defaulted to 20 characters</param>
        /// <returns>Returns the substring of 0 to the maxLength with ... at the back, if the string is longer than the max length</returns>
        public string Truncate(string value, int maxLength = 20)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            if (string.IsNullOrEmpty(value)) return value;
            string output = value.Length <= maxLength ? value : value.Substring(0, maxLength) + "...";

            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");

            return output;
        }

        /// <summary>
        /// Gets the file size in either bytes, kilo bytes, mega bytes or giga bytes accordingly.
        /// </summary>
        /// <param name="filepath">Full path of file.</param>
        /// <returns>Returns the file size.</returns>
        public string GetFileSize(string filepath)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            double size = Convert.ToDouble(new FileInfo(filepath).Length);
            string output = "";
            if (size > 1024 * 1024 * 1024)
                output += (size / 1024 / 1024 / 1024).ToString("#.##") + " GB";
            else if (size > 1024 * 1024)
                output += (size / 1024 / 1024).ToString("#.##") + " MB";
            else if (size > 1024)
                output += (size / 1024).ToString("#.##") + " KB";
            else
                output += size.ToString() + " B";

            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");

            return output;
        }

        public static bool WriteToLocal(byte[] content, string path)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            try
            {
                using (FileStream fs = System.IO.File.Create(path))
                {
                    fs.Write(content, 0, content.Length);
                }
                return true;
            }
            catch (Exception ex)
            {
                log.Error(ex.Message);
                return false;
            }
            finally
            {
                log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");
            }
        }
    }
}
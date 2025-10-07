using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Library;

namespace KIPFileDecryption.Helper
{
    public static class LocalFileHelper
    {
        private static readonly string LocalFolder = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\Local\KIP File Decryption\local");

        public static async Task CleanLocalFolder()
        {
            var directories = Directory.GetDirectories(LocalFolder);
            foreach (var directory in directories)
            {
                var reqCode = Path.GetFileName(directory);
                var getRequest = await ApiHelper.GetRequestByRequestCode(reqCode);
                if (getRequest.Item2 && getRequest.Item1.Status != Status.Approved)
                {
                    Directory.Delete(Path.Combine(LocalFolder, reqCode), true);
                }
            }
        }
    }
}

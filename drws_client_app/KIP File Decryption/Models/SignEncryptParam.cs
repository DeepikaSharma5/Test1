using System.Collections.Generic;
using KIPFileDecryption.View;
using Library.Models;

namespace KIPFileDecryption.Models
{
    public class SignEncryptParam
    {
        public List<FileObject> FileList { get; set; }
        public string ZipName { get; set; }
        public string FolderPath { get; set; }
        public string Cert { get; set; }
        public bool HasSign { get; set; }
        public string UserPin { get; set; }
        public IndeterminateProgressBar ProgressBar { get; set; }
        public RequestParam RequestParam { get; set; }
    }
}
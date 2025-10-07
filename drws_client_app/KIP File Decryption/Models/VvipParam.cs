using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KIPFileDecryption.View;
using Library.Models;

namespace KIPFileDecryption.Models
{
    public class VvipParam
    {
        public List<FileObject> FileList { get; set; }
        public string ZipName { get; set; }
        public string FolderPath { get; set; }
        public string UserPin { get; set; }
        public IndeterminateProgressBar ProgressBar { get; set; }
        public string RequestCode { get; set; }
        public int RequestId { get; set; }
        public string Remark { get; set; }
        public string AsCert { get; set; }
        public bool UploadAsFile { get; set; }
    }
}

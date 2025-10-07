using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KIPFileDecryption.View;

namespace KIPFileDecryption.Models
{
    public class ReUploadFilesParam
    {
        public string FileName { get; set; }
        public int RequestId { get; set; }
        public string UserPin { get; set; }
        public string TempFolderPath { get; set; }
        public string Remark { get; set; }
        public IndeterminateProgressBar ProgressBar { get; set; }
        public int Encryption { get; set; }
    }
}

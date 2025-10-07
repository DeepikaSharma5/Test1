using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KIPFileDecryption.View;

namespace KIPFileDecryption.Models
{
    public class DownloadFilesParam
    {
        public IndeterminateProgressBar ProgressBar { get; set; }
        public string UserPin { get; set; }
        public string SelectedFolder { get; set; }
        public string TempFolderPath { get; set; }
        public string Remark { get; set; }
    }
}

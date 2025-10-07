using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KIPFileDecryption.View;

namespace KIPFileDecryption.Models
{
    public class UploadFilesParam
    {
        public RequestParam RequestParam { get; set; }
        public IndeterminateProgressBar ProgressBar { get; set; }
        public string UserPin { get; set; }
        public int Encryption { get; set; }
    }
}

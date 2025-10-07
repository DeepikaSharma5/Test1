using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KIPFileDecryption.Models
{
    public class RequestParam
    {
        public string FileName { get; set; }
        public string RequestCode { get; set; }
        public int RequestId { get; set; }
        public string TempFolderPath { get; set; }
        public string Remark { get; set; }
        public int Encryption { get; set; }
    }
}

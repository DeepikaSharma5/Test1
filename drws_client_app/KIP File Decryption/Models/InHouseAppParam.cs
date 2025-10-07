using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KIPFileDecryption.Helper;
using KIPFileDecryption.View;
using Library;

namespace KIPFileDecryption.Models
{
    public class InHouseAppParam
    {
        public InHouseAppHelper InHouseAppHelper { get; set; }
        public Role Role { get; set; }
        public int RequestId { get; set; }
        public string FileName { get; set; }
        public string Token { get; set; }
        public string UserPin { get; set; }
        public string SessionKey { get; set; }
        public IndeterminateProgressBar ProgressBar { get; set; }
        public bool MergeResult { get; set; }
        public string Destination { get; set; }
        public string RequestCode { get; set; }
        public int VvipLevel { get; set; }
        public string PNPDeviceID { get; set; }
    }
}

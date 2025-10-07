using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Models
{
    public class ThumbdriveLog
    {
        public int RequestId { get; set; }
        public int UserId { get; set; }
        public DateTime DecryptionTime { get; set; }
        public string PnpDeviceId { get; set; }
    }
}

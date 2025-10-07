using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Models
{
    public class RequestLog
    {
        public int RequestId { get; set; }
        public DateTime SubmissionTime { get; set; }
        public DateTime? ApprovalTime { get; set; }
        public DateTime? DecryptionTime { get; set; }
    }
}

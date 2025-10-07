using System;
using Library;
using Library.Models;

namespace KIPFileDecryption.Models
{
    public class ClientRequest
    {
        public int Id { get; set; }
        public string RequestCode { get; set; }
        public Status Status { get; set; }
        public User RequestingOfficer { get; set; }
        public User ApprovingOfficer { get; set; }
        public User NotifyingOfficer { get; set; }
        public DateTime CreatedDateTime { get; set; }
        public DateTime UpdatedDateTime { get; set; }
        public string Purpose { get; set; }
        public string Remark { get; set; }
        public string OtherDestination { get; set; }
        public int NoOfFiles { get; set; }
        public string FileName { get; set; }
        public DateTime ExpiryDate { get; set; }
        public DateTime ClosedDate { get; set; }
        public int DestinationId { get; set; }
        public int ClassificationId { get; set; }
        public int SensitivityId { get; set; }
        public string DestinationName { get; set; }
        public string ClassificationName { get; set; }
        public string SensitivityName { get; set; }
        public int VvipLevel { get; set; }
        public string RequestorName { get; set; }
        public string ApproverName { get; set; }
        //public string NotifierName { get; set; }
        public string VipNoName { get; set; }
        public int Encryption { get; set; }
        public int DecryptionMode { get; set; }
    }
}
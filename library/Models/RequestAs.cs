using System;

namespace Library.Models
{
    public class RequestAs
    {
        public Library.Destination Destination;

        public int RequestId { get; set; }
        public string RequestCode { get; set; }
        public Status Status { get; set; }
        public string RequesterName { get; set; }
        public string RequesterNric { get; set; }
        public string RequesterRank { get; set; }
        public string ApproverName { get; set; }
        public string ApproverNric { get; set; }
        public string ApproverRank { get; set; }
        public DateTime DateCreated { get; set; }
        public DateTime LastUpdated { get; set; }
        public int NoOfFiles { get; set; }
        public string Purpose { get; set; }
        public string Remarks { get; set; }
        public int DestinationId { get; set; }
        public int ClassificationId { get; set; }
        public int SensitivityId { get; set; }
        public string DestinationName { get; set; }
        public string ClassificationName { get; set; }
        public string SensitivityName { get; set; }
        public string OtherDestination { get; set; }
        public string FileName { get; set; }
        public PersonalData PersonalData { get; set; }
        public int FileSent { get; set; }
        public SecurityClassification Classification { get; set; }
        public int Encryption { get; set; }
    }
}
using System;

namespace Library.Models
{
    //public class Request
    //{
    //    public int RequestId { get; set; }
    //    public string RequestCode { get; set; }
    //    public Status Status { get; set; }
    //    public int RequesterId { get; set; }
    //    public string RequesterName { get; set; }
    //    public int ApproverId { get; set; }
    //    public string ApprovalName { get; set; }
    //    public string ApprovalEmail { get; set; }
    //    public DateTime DateCreated { get; set; }
    //    public DateTime LastUpdated { get; set; }
    //    public int NoOfFiles { get; set; }
    //    public string Purpose { get; set; }
    //    public string Remarks { get; set; }
    //    public int DestinationId { get; set; }
    //    public int ClassificationId { get; set; }
    //    public int SensitivityId { get; set; }
    //    public string DestinationName { get; set; }
    //    public string ClassificationName { get; set; }
    //    public string SensitivityName { get; set; }
    //    public string OtherDestination { get; set; }
    //    public string FileName { get; set; }
    //    public PersonalData PersonalData { get; set; }
    //    public bool Confirmed { get; set; }
    //    public DateTime ExpiryDate { get; set; }
    //    public DateTime ClosedDate { get; set; }
    //}

    public class Request
    {
        public int RequestId { get; set; }
        public string RequestCode { get; set; }
        public Status Status { get; set; }
        public int RequesterId { get; set; }
        public string RequesterName { get; set; }
        public int ApproverId { get; set; }
        public string ApprovalName { get; set; }
        public string ApprovalEmail { get; set; }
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



        // To be remove
        //public string Destination { get; set; }
        public Library.Destination Destination { get; set; }



        //public string Classification { get; set; }
        public SecurityClassification Classification { get; set; }



        //public string PersonalData { get; set; }
        public PersonalData PersonalData { get; set; }



        public string SensitivityName { get; set; }
        public string OtherDestination { get; set; }
        public string VipComment { get; set; }
        public string FileName { get; set; }

        public bool Confirmed { get; set; }
        public DateTime ExpiryDate { get; set; }
        public DateTime ClosedDate { get; set; }
        public int VvipLevel { get; set; }
        public int VipApproverId { get; set; }
        public string VipApproverName { get; set; }
        public string RoUnit { get; set; }
        public string AoUnit { get; set; }
        public int Encryption { get; set; }
    }
}
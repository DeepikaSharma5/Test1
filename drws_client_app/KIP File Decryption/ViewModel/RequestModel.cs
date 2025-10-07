using System;
using System.Collections.ObjectModel;
using System.Reflection;
using KIPFileDecryption.Models;
using Library;
using log4net;

namespace KIPFileDecryption.ViewModel
{
    public class RequestModel
    {
        public int Index { get; set; }
        public int Id { get; set; }
        public string RequestCode { get; set; }
        public Status Status { get; set; }
        public string RequesterName { get; set; }
        public string ApproverName { get; set; }
        public DateTime DateCreated { get; set; }
        public DateTime DateUpdated { get; set; }
        public string Purpose { get; set; }
        public int DestinationId { get; set; }
        public int ClassificationId { get; set; }
        public int SensitivityId { get; set; }
        public string DestinationName { get; set; }
        public string ClassificationName { get; set; }
        public string SensitivityName { get; set; }
        public string OtherDestination { get; set; }
        public string Remark { get; set; }
        public string DisplayDestination { get; set; }
        public string StatusStr => Status.GetStatusString();
        public string DisplayPurpose { get; set; }
        public string DisplayRequester { get; set; }
        public string DisplayApprover { get; set; }
        public string DisplayExpiryDate { get; set; }
        public string DisplayDateCreated { get; set; }
        public string DisplayDateUpdated { get; set; }
        public DateTime DateExpiry { get; set; }
        public string VipNoName { get; set; }
        public string DisplayDecryptionMode { get; set; }
    }

    public static class RequestModelExtensions
    {
        public static string GetDisplayExpiryDate(this ClientRequest request)
        {
            string displayExpiryDate;
            if (request.Status == Status.Pending)
            {
                displayExpiryDate = request.ExpiryDate.ToString("dd/MM/yyyy hh:mm:ss tt");
            }

            else if (request.Status == Status.Approved)
            {
                displayExpiryDate = request.ClosedDate.ToString("dd/MM/yyyy hh:mm:ss tt");
            }
            else
            {
                displayExpiryDate = "";
            }

            return displayExpiryDate;
        }
        public static RequestModel ConvertToViewModel(this ClientRequest request)
        {
            if (request == null)
            {
                return new RequestModel();
            }

            var result = new RequestModel();
            try
            {
                result = new RequestModel
                {
                    Id = request.Id,
                    RequestCode = request.RequestCode,
                    Status = request.Status,
                    RequesterName = request.RequestorName,
                    ApproverName = request.ApproverName,
                    DateCreated = request.CreatedDateTime,
                    DateUpdated = request.UpdatedDateTime,
                    Purpose = request.Purpose,
                    OtherDestination = request.OtherDestination,
                    Remark = request.Remark,
                    DisplayDestination = ToDisplayDestination(request.DestinationName, request.OtherDestination),
                    DisplayPurpose = request.Purpose.ToDisplayPurpose(),
                    DisplayRequester = request.RequestingOfficer.Name.ToDisplayRequester(),
                    DisplayApprover = request.ApprovingOfficer.Name.ToDisplayApprover(),
                    DisplayExpiryDate = request.GetDisplayExpiryDate(),
                    DisplayDateCreated = request.CreatedDateTime.ToString("dd/MM/yyyy hh:mm:ss tt"),
                    DisplayDateUpdated = request.UpdatedDateTime.ToString("dd/MM/yyyy hh:mm:ss tt"),
                    DateExpiry = request.ExpiryDate,
                    DestinationId = request.DestinationId,
                    DestinationName = request.DestinationName,
                    ClassificationId = request.ClassificationId,
                    ClassificationName = request.ClassificationName,
                    SensitivityId = request.SensitivityId,
                    SensitivityName = request.SensitivityName,
                    VipNoName = request.VipNoName,
                    DisplayDecryptionMode = request.DecryptionMode.ToDisplayDecryptionMode()
                };
            }
            catch (Exception e)
            {
                var log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);
                log.Error(e.Message);
            }

            return result;
        }

        public static ObservableCollection<RequestModel> ConvertToViewModels(this ClientRequest[] requests)
        {
            var result = new ObservableCollection<RequestModel>();
            var index = 0;
            Array.ForEach(requests, request =>
            {
                string AOName;
                string ROName;
                AOName = (!string.IsNullOrEmpty(request.ApproverName)) ? request.ApproverName : request.ApprovingOfficer.Name.ToDisplayApprover();
                ROName = (!string.IsNullOrEmpty(request.RequestorName)) ? request.RequestorName : request.RequestingOfficer.Name.ToDisplayRequester();
                result.Add(new RequestModel
                {
                    Index = index++,
                    Id = request.Id,
                    RequestCode = request.RequestCode,
                    Status = request.Status,
                    RequesterName = ROName == null ? request.RequestingOfficer.Name : ROName,
                    ApproverName = AOName == null ? request.ApprovingOfficer.Name : AOName,
                    DateCreated = request.CreatedDateTime,
                    DateUpdated = request.UpdatedDateTime,
                    Purpose = request.Purpose,
                    OtherDestination = request.OtherDestination,
                    Remark = request.Remark,
                    DisplayDestination = ToDisplayDestination(request.DestinationName, request.OtherDestination),
                    DisplayPurpose = request.Purpose.ToDisplayPurpose(),
                    DisplayRequester = ROName.ToDisplayRequester() == null ? request.RequestingOfficer.Name.ToDisplayRequester() : ROName.ToDisplayRequester(),
                    DisplayApprover = AOName.ToDisplayApprover() == null ? request.ApprovingOfficer.Name.ToDisplayRequester() : AOName.ToDisplayApprover(),
                    DisplayExpiryDate = request.GetDisplayExpiryDate(),
                    DisplayDateCreated = request.CreatedDateTime.ToString("dd/MM/yyyy hh:mm:ss tt"),
                    DisplayDateUpdated = request.UpdatedDateTime.ToString("dd/MM/yyyy hh:mm:ss tt"),
                    DateExpiry = request.ExpiryDate,
                    DestinationId = request.DestinationId,
                    DestinationName = request.DestinationName,
                    ClassificationId = request.ClassificationId,
                    ClassificationName = request.ClassificationName,
                    SensitivityId = request.SensitivityId,
                    SensitivityName = request.SensitivityName,
                    DisplayDecryptionMode = request.DecryptionMode.ToDisplayDecryptionMode()
                });
            });
            return result;
        }

        private static string ToDisplayDecryptionMode(this int decryptionMode)
        {
            if (decryptionMode == 1)
            {
                return "Email";
            }
            else
            {
                return "FG";
            }
        }

        private static string ToDisplayPurpose(this string description)
        {
            const int lengthToCut = 30;
            if (description.Length <= lengthToCut) return description;
            var removeStr = description.Remove(lengthToCut);
            var resultStr = removeStr + "...";
            return resultStr;
        }

        private static string ToDisplayRequester(this string requester)
        {
            const int lengthToCut = 20;
            if (string.IsNullOrEmpty(requester))
            {
                return "";
            }
            if (requester.Length <= lengthToCut) return requester;
            var removeStr = requester.Remove(lengthToCut);
            var resultStr = removeStr + "...";
            return resultStr;
        }

        private static string ToDisplayApprover(this string approver)
        {
            const int lengthToCut = 20;
            if (string.IsNullOrEmpty(approver))
            {
                return "";
            }
            if (approver.Length <= lengthToCut) return approver;
            var removeStr = approver.Remove(lengthToCut);
            var resultStr = removeStr + "...";
            return resultStr;
        }

        private static string ToDisplayDestination(string destination, string otherDestination)
        {
            var strToAdd = string.IsNullOrEmpty(otherDestination) ? "" : ", " + otherDestination;
            var result = destination + strToAdd;
            return result;
        }
    }
}
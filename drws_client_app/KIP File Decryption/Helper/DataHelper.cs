using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using KIPFileDecryption.Models;
using Library;
using Library.Models;
using Newtonsoft.Json;

namespace KIPFileDecryption.Helper
{
    public static class DataHelper
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private static void AsyncLoggerDebug(string state, [CallerMemberName] string name = "")
        {
            Log.Debug(name + state);
        }

        public static Status ToStatus(this string value)
        {
            return (Status)Enum.Parse(typeof(Status), value);
        }

        public static async Task<ClientRequest> GetRequest(this Request request)
        {
            AsyncLoggerDebug("+");
            AsyncLoggerDebug(" - request: " + JsonConvert.SerializeObject(request));
            var requestingOfficerResult = await ApiHelper.GetUserById(request.RequesterId);
            AsyncLoggerDebug(" - RO: " + JsonConvert.SerializeObject(requestingOfficerResult));
            var approvingOfficerId = request.ApproverId;
            AsyncLoggerDebug(" - AOID: " + approvingOfficerId);
            var approvingOfficerResult = await ApiHelper.GetUserById(approvingOfficerId);
            AsyncLoggerDebug(" - AO: " + JsonConvert.SerializeObject(approvingOfficerResult));
            var notifyingOfficerId = request.VvipLevel == 1 ? request.VipApproverId : request.ApproverId;
            AsyncLoggerDebug(" - NOID: " + notifyingOfficerId);
            var notifyingingOfficerResult = await ApiHelper.GetUserById(notifyingOfficerId);
            AsyncLoggerDebug(" - NO: " + JsonConvert.SerializeObject(notifyingingOfficerResult));

            AsyncLoggerDebug("-");
            return new ClientRequest
            {
                Id = request.RequestId,
                RequestCode = request.RequestCode,
                Status = request.Status,
                RequestingOfficer = requestingOfficerResult.Item1,
                RequestorName = request.RequesterName,
                ApprovingOfficer = approvingOfficerResult.Item1,
                //ApproverName = request.ApprovalName,
                ApproverName = notifyingingOfficerResult.Item1.Name,
                NotifyingOfficer = notifyingingOfficerResult.Item1,
                //NotifierName = request.ApprovalName,
                CreatedDateTime = request.DateCreated,
                UpdatedDateTime = request.LastUpdated,
                Purpose = request.Purpose,
                OtherDestination = request.OtherDestination,
                Remark = request.Remarks,
                FileName = request.FileName,
                ExpiryDate = request.ExpiryDate,
                ClosedDate = request.ClosedDate,
                DestinationId = request.DestinationId,
                DestinationName = request.DestinationName,
                ClassificationId = request.ClassificationId,
                ClassificationName = request.ClassificationName,
                SensitivityId = request.SensitivityId,
                SensitivityName = request.SensitivityName,
                VvipLevel = request.VvipLevel,
                VipNoName = request.VipApproverName == null ? "" : request.VipApproverName,
                Encryption = request.Encryption,
                DecryptionMode = request.DecryptionMode,
            };
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> GetRequests(this List<Request> apiRequests)
        {
            AsyncLoggerDebug("+");
            var result = new List<ClientRequest>();
            var sessionValid = true;
            foreach (var request in apiRequests)
            {
                AsyncLoggerDebug(" - request: " + JsonConvert.SerializeObject(request));
                var requestingOfficerResult = await ApiHelper.GetUserById(request.RequesterId);
                AsyncLoggerDebug(" - RO: " + JsonConvert.SerializeObject(requestingOfficerResult));
                sessionValid = requestingOfficerResult.Item2;
                AsyncLoggerDebug(" - SessionValid: " + sessionValid);
                if (sessionValid)
                {
                    var approvingOfficerResult = await ApiHelper.GetUserById(request.ApproverId);
                    sessionValid = approvingOfficerResult.Item2;
                    if (sessionValid)
                    {
                        result.Add(new ClientRequest
                        {
                            Id = request.RequestId,
                            RequestCode = request.RequestCode,
                            Status = request.Status,
                            RequestingOfficer = requestingOfficerResult.Item1,
                            RequestorName = request.RequesterName,
                            ApprovingOfficer = approvingOfficerResult.Item1,
                            ApproverName = request.ApprovalName,
                            CreatedDateTime = request.DateCreated,
                            UpdatedDateTime = request.LastUpdated,
                            Purpose = request.Purpose,
                            OtherDestination = request.OtherDestination,
                            Remark = request.Remarks,
                            FileName = request.FileName,
                            ExpiryDate = request.ExpiryDate,
                            ClosedDate = request.ClosedDate,
                            DestinationId = request.DestinationId,
                            DestinationName = request.DestinationName,
                            ClassificationId = request.ClassificationId,
                            ClassificationName = request.ClassificationName,
                            SensitivityId = request.SensitivityId,
                            SensitivityName = request.SensitivityName,
                            VvipLevel = request.VvipLevel,
                            DecryptionMode = request.DecryptionMode,
                        });
                    }
                }
            }
            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(result, sessionValid);
        }
    }
}
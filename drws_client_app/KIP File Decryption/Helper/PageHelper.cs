using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using KIPFileDecryption.ViewModel;
using System.Management;

namespace KIPFileDecryption.Helper
{
    public static class PageHelper
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public static ObservableCollection<RequestModel> SortByHeader(
            ObservableCollection<RequestModel> filteredRequests, TextBlock header, ref TextBlock lastHeaderClicked,
            ref ListSortDirection lastDirection)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            if (header != null)
            {
                ListSortDirection direction;
                if (header != lastHeaderClicked || string.IsNullOrWhiteSpace(lastHeaderClicked.Text))
                {
                    direction = ListSortDirection.Ascending;
                }
                else
                {
                    direction = lastDirection == ListSortDirection.Ascending
                        ? ListSortDirection.Descending
                        : ListSortDirection.Ascending;
                }

                switch (header.Text)
                {
                    case "Request Code":
                        filteredRequests = direction == ListSortDirection.Ascending
                            ? new ObservableCollection<RequestModel>(
                                filteredRequests.OrderBy(x => Convert.ToInt32(x.RequestCode)))
                            : new ObservableCollection<RequestModel>(
                                filteredRequests.OrderByDescending(x => Convert.ToInt32(x.RequestCode)));
                        break;

                    case "Status":
                        filteredRequests = direction == ListSortDirection.Ascending
                            ? new ObservableCollection<RequestModel>(filteredRequests.OrderBy(x => x.Status.ToString())
                                .ThenBy(x => x.Id))
                            : new ObservableCollection<RequestModel>(filteredRequests.OrderByDescending(x => x.Status.ToString())
                                .ThenBy(x => x.Id));
                        break;

                    case "Approver":
                        filteredRequests = direction == ListSortDirection.Ascending
                            ? new ObservableCollection<RequestModel>(
                                filteredRequests.OrderBy(x => x.ApproverName).ThenBy(x => x.Id))
                            : new ObservableCollection<RequestModel>(
                                filteredRequests.OrderByDescending(x => x.ApproverName).ThenBy(x => x.Id));
                        break;

                    case "Requester":
                        filteredRequests = direction == ListSortDirection.Ascending
                            ? new ObservableCollection<RequestModel>(
                                filteredRequests.OrderBy(x => x.RequesterName).ThenBy(x => x.Id))
                            : new ObservableCollection<RequestModel>(
                                filteredRequests.OrderByDescending(x => x.RequesterName).ThenBy(x => x.Id));
                        break;

                    case "Date Updated":
                        filteredRequests = direction == ListSortDirection.Ascending
                            ? new ObservableCollection<RequestModel>(filteredRequests.OrderBy(x => x.DateUpdated)
                                .ThenBy(x => x.Id))
                            : new ObservableCollection<RequestModel>(
                                filteredRequests.OrderByDescending(x => x.DateUpdated).ThenBy(x => x.Id));
                        break;

                    case "Date Created":
                        filteredRequests = direction == ListSortDirection.Ascending
                            ? new ObservableCollection<RequestModel>(filteredRequests.OrderBy(x => x.DateCreated)
                                .ThenBy(x => x.Id))
                            : new ObservableCollection<RequestModel>(
                                filteredRequests.OrderByDescending(x => x.DateCreated).ThenBy(x => x.Id));
                        break;
                    case "Date of Expiry":
                        filteredRequests = direction == ListSortDirection.Ascending
                            ? new ObservableCollection<RequestModel>(filteredRequests.OrderBy(x => x.DateExpiry)
                                .ThenBy(x => x.Id))
                            : new ObservableCollection<RequestModel>(
                                filteredRequests.OrderByDescending(x => x.DateCreated).ThenBy(x => x.Id));
                        break;
                }

                lastHeaderClicked = header;
                lastDirection = direction;
                Log.Debug(methodName + "-");
                return filteredRequests;
            }

            Log.Debug(methodName + "-null");
            return filteredRequests;
        }

        public static ObservableCollection<RequestModel> ReAssignFilteredRequestsIndex(ObservableCollection<RequestModel> filteredRequests)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            var index = 0;
            var newRequests = new List<RequestModel>();
            foreach (var request in filteredRequests)
            {
                newRequests.Add(new RequestModel
                {
                    Index = index++,
                    Id = request.Id,
                    RequestCode = request.RequestCode,
                    Status = request.Status,
                    RequesterName = request.RequesterName,
                    ApproverName = request.ApproverName,
                    DateCreated = request.DateCreated,
                    DateUpdated = request.DateUpdated,
                    Purpose = request.Purpose,
                    OtherDestination = request.OtherDestination,
                    Remark = request.Remark,
                    DisplayDestination = request.DisplayDestination,
                    DisplayPurpose = request.DisplayPurpose,
                    DisplayRequester = request.DisplayRequester,
                    DisplayApprover = request.DisplayApprover,
                    DisplayExpiryDate = request.DisplayExpiryDate,
                    DisplayDateCreated = request.DisplayDateCreated,
                    DisplayDateUpdated = request.DisplayDateUpdated,
                    DateExpiry = request.DateExpiry,
                    DestinationId = request.DestinationId,
                    DestinationName = request.DestinationName,
                    ClassificationId = request.ClassificationId,
                    ClassificationName = request.ClassificationName,
                    SensitivityId = request.SensitivityId,
                    SensitivityName = request.SensitivityName,
                    DisplayDecryptionMode = request.DisplayDecryptionMode,
                });
            }

            Log.Debug(methodName + "-");
            return new ObservableCollection<RequestModel>(newRequests);
        }

        public static int GetTotalPages(int filteredRequestsCount)
        {
            var totalPages = (int)Math.Ceiling((double)filteredRequestsCount / 10);

            return totalPages;
        }

        public static DateTime ValidateToDate(DateTime fromDate, DateTime toDate)
        {
            return DateTime.Compare(fromDate, toDate) == 1 ? fromDate : toDate;
        }

        public static DateTime ValidateFromDate(DateTime fromDate, DateTime toDate)
        {
            return DateTime.Compare(fromDate, toDate) == 1 ? toDate : fromDate;
        }

        public static bool CheckFolderRemovable(string folderPath)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            Log.Debug(methodName + "+");
            bool result = false;
            try
            {
                result = false;
                var drivers = DriveInfo.GetDrives();
                var removableDrivers = drivers.Where(x => x.DriveType == DriveType.Removable).Select(x => x.Name).ToList();
                var rootPath = Path.GetPathRoot(folderPath);
                if (removableDrivers.Contains(rootPath))
                {
                    result = true;
                }
            }
            catch (Exception e)
            {
                Log.Error($"{methodName}:  {e.Message}");
            }
            Log.Debug(methodName + "-");
            return result;
        }

        public static string GetPNPDeviceID(string folderName)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            string pnpDeviceID = "";
            string serialNumber = "";

            try
            {
                string driveName = folderName.Substring(0, 3);
                ManagementObjectSearcher mosDisks = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'");
                foreach (ManagementObject moDisk in mosDisks.Get())
                {
                    foreach (ManagementObject o in moDisk.GetRelated("Win32_DiskPartition"))
                    {
                        foreach (ManagementObject i in o.GetRelated("Win32_LogicalDisk"))
                        {
                            if (string.Format("{0}\\", i["Name"]) == driveName)
                            {
                                pnpDeviceID = moDisk["PNPDeviceID"].ToString();
                                serialNumber = moDisk["SerialNumber"].ToString();
                            }
                        }
                    }
                }
                //Accounting for last digit overwrite bug
                serialNumber = serialNumber.Substring(0, serialNumber.Length-1);
                
                //Trying to get hardwareInfo
                ManagementObjectSearcher searcher = new ManagementObjectSearcher($"Select * From Win32_PnpEntity where PNPClass='USB' and PnPDeviceID like '%{serialNumber}%'");
                ManagementObjectCollection deviceCollection = searcher.Get();
                foreach (var device in deviceCollection)
                {
                    try
                    {
                        return (string)device.GetPropertyValue("PNPDeviceID");
                    }
                    catch (Exception e)
                    {
                        Log.Info($"{methodName}: Attempt to get HardwareId failed, {e.Message}");
                        return pnpDeviceID;
                    }
                }
                return "Unknown";
            }
            catch (Exception e)
            {
                Log.Info($"{methodName}: Attempt to get PNPDeviceID failed, {e.Message}");
                return "Unknown";
            }
        }

        public static bool IsDirectoryWritable(string dirPath, bool throwIfFails = false)
        {
            try
            {
                using (FileStream fs = File.Create(
                    Path.Combine(
                        dirPath,
                        Path.GetRandomFileName()
                    ),
                    1,
                    FileOptions.DeleteOnClose)
                )
                { }
                return true;
            }
            catch
            {
                if (throwIfFails)
                    throw;
                else
                    return false;
            }
        }
    }
}
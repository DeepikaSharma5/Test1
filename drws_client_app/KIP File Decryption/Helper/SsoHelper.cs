using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Library.Models;

namespace KIPFileDecryption.Helper
{
    public static class SsoHelper
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private static void AsyncLoggerError(string state, [CallerMemberName] string name = "")
        {
            Log.Error(name + state);
        }
        private static void AsyncLoggerDebug(string state, [CallerMemberName] string name = "")
        {
            Log.Debug(name + state);
        }
        public static async Task<Tuple<bool, string>> GetCurrentUserName()
        {
            AsyncLoggerDebug("+");
            bool success;
            string result;
            var upn = System.DirectoryServices.AccountManagement.UserPrincipal.Current.UserPrincipalName;
            if (upn.ToLower().Contains("dsta"))
            {
                try
                {
                    var strArr = upn.Split('@');
                    var accountName = strArr[0];
                    result = await ApiHelper.GetUpnByAccountName(new User { AccountName = accountName });
                    success = true;
                }
                catch (Exception e)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                    success = false;
                    result = e.Message;
                }
            }
            else
            {
                success = true;
                result = upn;
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, string>(success, result);
        }
    }
}
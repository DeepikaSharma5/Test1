using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KIPFileDecryption.Helper
{
    public static class Censor
    {
        public static string CensorSessionKey(string Key, String LogMessage)
        {
            if (!string.IsNullOrWhiteSpace(Key))
            {
                return (LogMessage.Replace(Key, "SessionKey"));
            }
            else
            {
                return LogMessage;
            }
        }
        public static string CensorSessionKeyResponse(String Response)
        {
            try
            {
                String SessionKey = JObject.Parse(Response)["sessionkey"].ToString();
                return CensorSessionKey(SessionKey, Response);
            }
            catch
            {
                return Response;
            }
        }
    }
}

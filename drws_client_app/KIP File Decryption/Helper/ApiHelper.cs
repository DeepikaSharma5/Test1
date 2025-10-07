using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Runtime.CompilerServices;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using KIPFileDecryption.Data;
using KIPFileDecryption.Models;
using Library;
using Library.Models;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Configuration;

namespace KIPFileDecryption.Helper
{
    public static class ApiHelper
    {
        private static readonly HttpClient _client;

        private static readonly ILog Log =
            LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        private static void AsyncLoggerInfo(string state, [CallerMemberName] string name = "")
        {
            Log.Info(name + state);
        }
        private static void AsyncLoggerError(string state, [CallerMemberName] string name = "")
        {
            Log.Error(name + state);
        }
        private static void AsyncLoggerDebug(string state, [CallerMemberName] string name = "")
        {
            Log.Debug(name + state);
        }

        static ApiHelper()
        {
            _client = GetClient();
        }

        private static HttpClient GetClient()
        {
            AsyncLoggerDebug("+");
            HttpClientHandler handler = new HttpClientHandler();
            handler.UseDefaultCredentials = true;
            handler.PreAuthenticate = true;
            var client = new HttpClient(handler);
            try
            {
                String RequestTimeout = ConfigurationManager.AppSettings["RequestTimeout"];
                int RequestTimeoutInt; 
                if (Int32.TryParse(RequestTimeout, out RequestTimeoutInt) && !string.IsNullOrEmpty(RequestTimeout) ) {
                    client.Timeout = TimeSpan.FromSeconds(RequestTimeoutInt);
                }
                var apiBase = ConfigHelper.GetString("ApiBase");
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                ServicePointManager.ServerCertificateValidationCallback =
                    delegate
                    {
                        return true;
                    };
                client.BaseAddress = new Uri(apiBase);
                client.DefaultRequestHeaders.Accept.Clear();
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                AsyncLoggerDebug("HttpClient Initialize Success");
            }
            catch (Exception e)
            {
                Log.Error($"{new StackTrace().GetFrame(0).GetMethod().Name}: {e.Message}");
            }

            AsyncLoggerDebug("-");
            return client;
        }

        public static async Task<Tuple<Token, bool>> GetTokenAsync()
        {
            AsyncLoggerDebug("+");
            var clientId = ConfigHelper.GetString("clientid");
            var clientSecret = ConfigHelper.GetString("clientsecret");
            var token = new Token();
            var isSuccessful = false;
            var body = $"grant_type=client_credentials&client_id={clientId}&client_secret={clientSecret}";
            var headerBytes = Encoding.UTF8.GetBytes(clientId + ":" + clientSecret);
            var content = new StringContent(body, Encoding.UTF8, "application/x-www-form-urlencoded");
            var authHeader = Convert.ToBase64String(headerBytes);

            using (HttpClient client = GetClient())
            {
                try
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("BASIC", authHeader);
                    using (var response = await client.PostAsync("token", content))
                    {
                        AsyncLoggerDebug(" - responseStatusCode: " + response.IsSuccessStatusCode);
                        if (response.IsSuccessStatusCode)
                        {
                            var resultString = await response.Content.ReadAsStringAsync();
                            token = JsonConvert.DeserializeObject<Token>(resultString);
                            isSuccessful = true;
                        }
                        else
                            AsyncLoggerInfo(string.Format(" - Msg:  posttAsyncStatusCode: {0}", response.StatusCode.ToString()));
                    }
                }
                catch (Exception e)
                {
                    AsyncLoggerError(string.Format(" - Error: {0}", e.Message));
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<Token, bool>(token, isSuccessful);
        }

        public static async Task<string> GetUpnByAccountName(User user)
        {
            AsyncLoggerDebug("+");
            var result = "";
            string path = "api/v1/login/get_upn";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(user), Encoding.UTF8, "application/json");
            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                AsyncLoggerDebug(" - Status Code: " + response.StatusCode);
                AsyncLoggerDebug("get_upn api success");
                string resultString = await response.Content.ReadAsStringAsync();
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    result = JObject.Parse(resultString)["body"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return result;
        }

        public static async Task<bool> UpdateSessionKey()
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/login/refresh_session";
            var success = false;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                AsyncLoggerDebug(" - Status Code: " + response.StatusCode);
                string result = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - Update session key return result: " + Censor.CensorSessionKeyResponse(result));
                var error = Convert.ToInt32(JObject.Parse(result)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                    success = true;
                }
            }
            AsyncLoggerDebug(" - success: " + success);
            AsyncLoggerDebug("-");
            return success;
        }

        public static async Task<Tuple<bool, User, string>> GetUserUat(LoginUat loginUat)
        {
            AsyncLoggerDebug("+");
            var result = false;
            var user = new User();
            var errorMsg = "";
            string path = "api/v1/login/get_user_uat/";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(loginUat), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                AsyncLoggerDebug(" - Status Code: " + response.StatusCode);
                string resultString = await response.Content.ReadAsStringAsync();
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    result = true;
                    user = JsonConvert.DeserializeObject<User>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 2 || error == 5)
                {
                    errorMsg = "You are not authorised to access this application";
                }
                else
                {
                    errorMsg = "Unable to connect to the Server. Please try again later.";
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, User, string>(result, user, errorMsg);
        }

        public static async Task<Tuple<bool, User, string>> GetUserSso(string username)
        {
            AsyncLoggerDebug("+");
            var result = false;
            var user = new User();
            var errorMsg = "";
            string path = $"api/v1/login/get_user/{username}/{SessionData.Network}";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            using (HttpResponseMessage response = await _client.GetAsync(path))
            {
                AsyncLoggerDebug(" - Status code: " + response.StatusCode);
                AsyncLoggerDebug(" - get_user api calling success");
                string resultString = await response.Content.ReadAsStringAsync();
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    result = true;
                    user = JsonConvert.DeserializeObject<User>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 2 || error == 5)
                {
                    errorMsg = "You are not authorised to access this application";
                }
                else
                {
                    errorMsg = "Unable to connect to the Server. Please try again later.";
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, User, string>(result, user, errorMsg);
        }

        public static async Task<Tuple<User, bool>> GetUserById(int userId)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/user/get_user/{userId}";
            var user = new User();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string result = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - result: " + Censor.CensorSessionKeyResponse(result));
                var error = Convert.ToInt32(JObject.Parse(result)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    user = JsonConvert.DeserializeObject<User>(JObject.Parse(result)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<User, bool>(user, sessionValid);
        }

        public static async Task<Tuple<List<User>, bool>> GetApprovers()
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/user/get_approvers/";
            var users = new List<User>();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = true
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string result = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - result: " + Censor.CensorSessionKeyResponse(result));
                var error = Convert.ToInt32(JObject.Parse(result)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    users = JsonConvert.DeserializeObject<List<User>>(JObject.Parse(result)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<User>, bool>(users, sessionValid);
        }

        public static async Task<Tuple<AppSettingData, bool>> GetAppSettingData()
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/settings/get_current_settings";
            var settingData = new AppSettingData();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string result = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - result: " + Censor.CensorSessionKeyResponse(result));
                var error = Convert.ToInt32(JObject.Parse(result)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    settingData = JsonConvert.DeserializeObject<AppSettingData>(JObject.Parse(result)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<AppSettingData, bool>(settingData, sessionValid);
        }

        public static async Task<Tuple<ClientRequest, bool>> GetRequestByRequestId(int requestId)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/request/get_request_details/{requestId}";
            var sessionValid = true;
            var request = new Request();
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string result = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - result: " + Censor.CensorSessionKeyResponse(result));
                var error = Convert.ToInt32(JObject.Parse(result)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    request = JsonConvert.DeserializeObject<Request>(JObject.Parse(result)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                    return new Tuple<ClientRequest, bool>(new ClientRequest(), true);
                }
                else
                {
                    return new Tuple<ClientRequest, bool>(new ClientRequest(), true);
                }
            }

            var clientRequest = await request.GetRequest();

            AsyncLoggerDebug("-");
            return new Tuple<ClientRequest, bool>(clientRequest, sessionValid);
        }

        public static async Task<Tuple<ClientRequest, bool>> GetRequestByRequestCode(string requestCode)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/request/get_request_details_code/{requestCode}";
            var sessionValid = true;
            var request = new Request();
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string result = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - result: " + Censor.CensorSessionKeyResponse(result));
                var error = Convert.ToInt32(JObject.Parse(result)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    request = JsonConvert.DeserializeObject<Request>(JObject.Parse(result)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                    return new Tuple<ClientRequest, bool>(new ClientRequest(), true);
                }
                else
                {
                    return new Tuple<ClientRequest, bool>(new ClientRequest(), true);
                }
            }

            var clientRequest = await request.GetRequest();

            AsyncLoggerDebug("-");
            return new Tuple<ClientRequest, bool>(clientRequest, sessionValid);
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> GetRoPendingRequests()
        {
            AsyncLoggerDebug("+");
            string path = "api/v1/request/get_ro_requests/pending/";
            var requests = new List<Request>();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    requests = JsonConvert.DeserializeObject<List<Request>>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            var getRequests = await requests.GetRequests();
            var clientRequests = getRequests.Item1;
            if (!getRequests.Item2)
            {
                sessionValid = false;
                AsyncLoggerInfo(string.Format(" - Msg: getRequest: {0}, sessionValid: {1}", getRequests.Item2, sessionValid));
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(clientRequests, sessionValid);
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> GetRoHistoryRequests()
        {
            AsyncLoggerDebug("+");
            string path = "api/v1/request/get_ro_requests/history/";
            var requests = new List<Request>();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    requests = JsonConvert.DeserializeObject<List<Request>>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }
            var getRequests = await requests.GetRequests();
            var clientRequests = getRequests.Item1;
            if (!getRequests.Item2)
            {
                sessionValid = false;
                AsyncLoggerInfo(string.Format(" - Msg: getRequest: {0}, sessionValid: {1}", getRequests.Item2, sessionValid));
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(clientRequests, sessionValid);
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> GetAoPendingRequests()
        {
            AsyncLoggerDebug("+");
            string path = "api/v1/request/get_ao_requests/pending/";
            var requests = new List<Request>();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    requests = JsonConvert.DeserializeObject<List<Request>>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }
            var getRequests = await requests.GetRequests();
            var clientRequests = getRequests.Item1;
            if (!getRequests.Item2)
            {
                sessionValid = false;
                AsyncLoggerInfo(string.Format(" - Msg: getRequest: {0}, sessionValid: {1}", getRequests.Item2, sessionValid));
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(clientRequests, sessionValid);
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> GetAoHistoryRequests()
        {
            AsyncLoggerDebug("+");
            string path = "api/v1/request/get_ao_requests/history/";
            var requests = new List<Request>();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    requests = JsonConvert.DeserializeObject<List<Request>>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }
            var getRequests = await requests.GetRequests();
            var clientRequests = getRequests.Item1;
            if (!getRequests.Item2)
            {
                sessionValid = false;
                AsyncLoggerInfo(string.Format(" - Msg: getRequest: {0}, sessionValid: {1}", getRequests.Item2, sessionValid));
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(clientRequests, sessionValid);
        }

        public static async Task<Tuple<bool, string, bool, bool>> CreateRequest(Request request)
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/request/create_request/";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            string returnStr;
            var isSuccessful = false;
            var sessionValid = true;
            var createFailed = false;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = request
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    isSuccessful = true;
                    returnStr = JObject.Parse(resultString)["body"]["NewRequestId"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                    returnStr = JObject.Parse(resultString)["message"].ToString();
                }
                else if (error == 99)
                {
                    returnStr = JObject.Parse(resultString)["message"].ToString();
                }
                else if (error == 4)
                {
                    createFailed = true;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, createFailed: {1}", error, createFailed));
                    returnStr = "0";
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else
                {
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}", error));
                    returnStr = JObject.Parse(resultString)["message"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, string, bool, bool>(isSuccessful, returnStr, sessionValid, createFailed);
        }

        public static async Task<Tuple<bool, bool>> RejectRequest(Request request)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/request/reject_request/{request.RequestId}";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var result = false;
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = request
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                var updated = Convert.ToBoolean(JObject.Parse(resultString)["body"]);
                AsyncLoggerDebug(" - error: " + error + " updated: " + updated);
                if (error == 0 && updated)
                {
                    result = true;
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                    sessionValid = false;
                }
                else
                {
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, RequestReject: {1}", error, updated));
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, bool>(result, sessionValid);
        }

        public static async Task<Tuple<bool, bool>> ApproveRequest(Request request)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/request/approve_request_dynamic/{request.RequestId}/";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var result = false;
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = request
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                var updated = Convert.ToBoolean(JObject.Parse(resultString)["body"]);
                AsyncLoggerDebug(" - error: " + error + " updated: " + updated);
                if (error == 0 && updated)
                {
                    result = true;
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else
                {
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, ApproveRequest: {1}", error, updated));
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, bool>(result, sessionValid);
        }

        public static async Task<Tuple<bool, bool>> ApproveRequestVvip(Request request, bool uploadAsFile)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/request/approve_request_vvip_dynamic/{request.RequestId}/{uploadAsFile}";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var result = false;
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = request
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    result = true;
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, bool>(result, sessionValid);
        }

        public static async Task<Tuple<bool, bool>> AddFileMetadataAsync(MetaData metaData)
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/file/add_meta_data/";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var result = false;
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = metaData
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    result = true;
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, bool>(result, sessionValid);
        }

        public static async Task<Tuple<List<MetaData>, bool>> GetFileMetadataAsync(int requestId)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/file/get_meta_data/{requestId}";
            var resultList = new List<MetaData>();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string result = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - result: " + Censor.CensorSessionKeyResponse(result));
                var error = Convert.ToInt32(JObject.Parse(result)["error"]);
                AsyncLoggerDebug(" - error: " + error);
                if (error == 0)
                {
                    resultList = JsonConvert.DeserializeObject<List<MetaData>>(JObject.Parse(result)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error == 2)
                {
                    SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<MetaData>, bool>(resultList, sessionValid);
        }

        public static async Task<Tuple<List<string>, bool, bool>> UploadFileAsync(string fileName, int requestId, string folder,
            string tempFolderPath)
        {
            AsyncLoggerDebug("+");
            var fileChunks = new List<string>();
            var sessionValid = true;
            var chunkUpload = true;
            Utils ut = new Utils
            {
                FileName = fileName,
                TempFolder = tempFolderPath,
                FileParts = new List<string>()
            };

            if (!Directory.Exists(ut.TempFolder))
                Directory.CreateDirectory(ut.TempFolder);

            ut.MaxFileSizeMB = 1;
            bool result = UtilsHelper.SplitFile(ut);
            if (result)
            {
                foreach (string fileChunk in ut.FileParts)
                {
                    _client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

                    using (MultipartFormDataContent content = new MultipartFormDataContent())
                    {
                        ByteArrayContent fileContent = new ByteArrayContent(File.ReadAllBytes(fileChunk));
                        fileContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
                        {
                            FileName = Path.GetFileName(fileChunk)
                        };
                        content.Add(fileContent);

                        var path = $"api/v1/file/upload_file_chunks/{requestId}/{folder}/{SessionData.SessionKey}";
                        AsyncLoggerDebug(" - path: " + path);
                        using (HttpResponseMessage response = await _client.PostAsync(path, content))
                        {
                            string apiOutput = await response.Content.ReadAsStringAsync();
                            var error = Convert.ToInt32(JObject.Parse(apiOutput)["error"]);
                            AsyncLoggerDebug(" - error: " + error);
                            if (error == 0)
                            {
                                string body = JObject.Parse(apiOutput)["body"].ToString();
                                fileChunks.Add(body);
                            }
                            else if(error == 1)
                            {
                                sessionValid = false;
                                AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                            }
                            else if (error == 3)
                            {
                                chunkUpload = false;
                                AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, Error uploading FileChuck", error));
                            }
                        }
                    }

                    File.Delete(fileChunk);
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<string>, bool, bool>(fileChunks, sessionValid, chunkUpload);
        }

        public static async Task<Tuple<bool, bool>> UploadHashAsync(int requestId, string hash, string folder)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/file/check_upload_hash/{requestId}/{hash}/{folder}";

            var result = false;
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string output = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - output: " + Censor.CensorSessionKeyResponse(output));
                var error = Convert.ToInt32(JObject.Parse(output)["error"]);
                if (error == 0)
                {
                    result = (bool)JObject.Parse(output)["body"];
                    SessionData.SessionKey = JObject.Parse(output)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(output)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, bool>(result, sessionValid);
        }

        public static async Task<Tuple<bool, bool>> UploadHashVvipAsync(int requestId, string hash, string folder)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/file/check_upload_hash_vvip/{requestId}/{hash}/{folder}";

            var result = false;
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string output = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - output: " + Censor.CensorSessionKeyResponse(output));
                var error = Convert.ToInt32(JObject.Parse(output)["error"]);
                if (error == 0)
                {
                    result = (bool)JObject.Parse(output)["body"];
                    SessionData.SessionKey = JObject.Parse(output)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(output)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, bool>(result, sessionValid);
        }

        public static async Task<Tuple<bool, FileHash, bool, bool>> DownloadFileAsync(int requestId, string role, string pnpdeviceID)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/file/download_file/{requestId}/{role}";
            var success = false;
            var sessionValid = true;
            var fileHash = new FileHash();
            var fileExist = true;

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = pnpdeviceID,
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string output = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - output: " + Censor.CensorSessionKeyResponse(output));
                var error = Convert.ToInt32(JObject.Parse(output)["error"]);
                if (error == 0)
                {
                    success = true;
                    fileHash =
                        JsonConvert.DeserializeObject<FileHash>(JObject.Parse(output)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(output)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error == 2)
                {
                    fileExist = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, File doesn't exist", error));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(output)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, FileHash, bool, bool>(success, fileHash, sessionValid, fileExist);
        }

        public static async Task<Tuple<bool, FileHash, bool>> DownloadFileVvipAsync(int requestId, string pnpdeviceID)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/file/download_file_vvip/{requestId}";
            var success = false;
            var sessionValid = true;
            var fileHash = new FileHash();

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = pnpdeviceID,
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string output = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - output: " + Censor.CensorSessionKeyResponse(output));
                var error = Convert.ToInt32(JObject.Parse(output)["error"]);
                if (error == 0)
                {
                    success = true;
                    fileHash =
                        JsonConvert.DeserializeObject<FileHash>(JObject.Parse(output)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(output)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(output)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, FileHash, bool>(success, fileHash, sessionValid);
        }

        public static async Task<Tuple<List<string>, bool>> DownloadChunk(List<string> fileChunks, string tempFolder)
        {
            AsyncLoggerDebug("+");
            List<string> tempFiles = new List<string>();
            var sessionValid = true;

            foreach (string fileChunk in fileChunks)
            {
                var stringBytes = Encoding.UTF8.GetBytes(fileChunk);
                var base64FileChunk = Convert.ToBase64String(stringBytes);
                var path = $"api/v1/file/download_chunk/{base64FileChunk}";

                _client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

                var apiData = new ApiData
                {
                    SessionKey = SessionData.SessionKey,
                };
                HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

                using (HttpResponseMessage responseMessage = await _client.PostAsync(path, httpContent))
                {
                    AsyncLoggerDebug(" - responseStatusCode: " + responseMessage.IsSuccessStatusCode);
                    if (responseMessage.IsSuccessStatusCode)
                    {
                        if (responseMessage.ReasonPhrase == "Invalid Session Key")
                        {
                            sessionValid = false;
                            AsyncLoggerInfo(string.Format(" - Msg: sessionValid: {0}, sessionValid: {1}", sessionValid, sessionValid));
                        }
                        else
                        {
                            Stream chunk = await responseMessage.Content.ReadAsStreamAsync();
                            string downloadPath = Path.Combine(tempFolder, Path.GetFileName(fileChunk));

                            tempFiles.Add(downloadPath);

                            using (FileStream stream = new FileStream(downloadPath, FileMode.Create))
                            {
                                chunk.CopyTo(stream);
                            }
                        }
                    }
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<string>, bool>(tempFiles, sessionValid);
        }

        public static async Task<Tuple<string, bool>> GetCert(GetCert getCert)
        {
            AsyncLoggerDebug("+");
            var key = "";
            var sessionValid = true;
            string path = $"api/v1/user/get_cert";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = getCert
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                string resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    key = JObject.Parse(resultString)["body"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<string, bool>(key, sessionValid);
        }

        public static async Task<Tuple<string, bool>> GetAsGeCert()
        {
            AsyncLoggerDebug("+");
            var key = "";
            var sessionValid = true;
            string path = "api/v1/user/get_as_cert";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    key = JObject.Parse(resultString)["body"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<string, bool>(key, sessionValid);
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> SearchRoRequestHistory(RequestSearchWs search)
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/request/get_ro_requests/history/search/";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var requests = new List<Request>();
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = search
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    requests = JsonConvert.DeserializeObject<List<Request>>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }
            var getRequests = await requests.GetRequests();
            var clientRequests = getRequests.Item1;
            if (!getRequests.Item2)
            {
                sessionValid = false;
                AsyncLoggerInfo(string.Format(" - Msg: getRequest: {0}, sessionValid: {1}", getRequests.Item2, sessionValid));
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(clientRequests, sessionValid);
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> SearchRoRequestPending(RequestSearchWs search)
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/request/get_ro_requests/pending/search/";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var requests = new List<Request>();
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = search
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    requests = JsonConvert.DeserializeObject<List<Request>>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }
            var getRequests = await requests.GetRequests();
            var clientRequests = getRequests.Item1;
            if (!getRequests.Item2)
            {
                sessionValid = false;
                AsyncLoggerInfo(string.Format(" - Msg: getRequest: {0}, sessionValid: {1}", getRequests.Item2, sessionValid));
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(clientRequests, sessionValid);
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> SearchAoRequestHistory(RequestSearchWs search)
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/request/get_ao_requests/history/search/";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var requests = new List<Request>();
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = search
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    requests = JsonConvert.DeserializeObject<List<Request>>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }
            var getRequests = await requests.GetRequests();
            var clientRequests = getRequests.Item1;
            if (!getRequests.Item2)
            {
                sessionValid = false;
                AsyncLoggerInfo(string.Format(" - Msg: getRequest: {0}, sessionValid: {1}", getRequests.Item2, sessionValid));
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(clientRequests, sessionValid);
        }

        public static async Task<Tuple<List<ClientRequest>, bool>> SearchAoRequestPending(RequestSearchWs search)
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/request/get_ao_requests/pending/search/";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var requests = new List<Request>();
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = search
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    requests = JsonConvert.DeserializeObject<List<Request>>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }
            var getRequests = await requests.GetRequests();
            var clientRequests = getRequests.Item1;
            if (!getRequests.Item2)
            {
                sessionValid = false;
                AsyncLoggerInfo(string.Format(" - Msg: getRequest: {0}, sessionValid: {1}", getRequests.Item2, sessionValid));
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<ClientRequest>, bool>(clientRequests, sessionValid);
        }

        public static async Task<Tuple<bool, bool>> CancelRequest(int requestId)
        {
            AsyncLoggerDebug("+");
            var path = $"api/v1/request/cancel_request/{requestId}";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var result = false;
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    result = true;
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, bool>(result, sessionValid);
        }

        public static async Task<Tuple<MappingDetails, bool>> GetMappingDetails()
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/settings/get_data";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);
            var mappingDetails = new MappingDetails();
            var sessionValid = true;

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    mappingDetails = JsonConvert.DeserializeObject<MappingDetails>(JObject.Parse(resultString)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<MappingDetails, bool>(mappingDetails, sessionValid);
        }

        public static async Task<Tuple<CDMappingNames, bool>> GetCdmappingNames()
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/request/get_cdmapping_name";
            var cdMappingNames = new CDMappingNames();
            var sessionValid = true;
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                var statusCode = response.StatusCode;
                if (statusCode!= HttpStatusCode.OK)
                {
                    cdMappingNames.ClassName = "Classification";
                    cdMappingNames.DesName = "Destination";
                    cdMappingNames.SenName = "Sensitivity";
                }
                else
                {
                    string result = await response.Content.ReadAsStringAsync();
                    AsyncLoggerDebug(" - result: " + Censor.CensorSessionKeyResponse(result));
                    var error = Convert.ToInt32(JObject.Parse(result)["error"]);
                    if (error == 0)
                    {
                        cdMappingNames = JsonConvert.DeserializeObject<CDMappingNames>(JObject.Parse(result)["body"].ToString());
                        SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                    }
                    else if (error == 1)
                    {
                        sessionValid = false;
                        AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                    }
                    else if (error != 99)
                    {
                        SessionData.SessionKey = JObject.Parse(result)["sessionkey"].ToString();
                    }
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<CDMappingNames, bool>(cdMappingNames, sessionValid);
        }

        public static async Task<Tuple<List<string>, bool>> DeleteFileAsync(int requestId, string folder)
        {
            AsyncLoggerDebug("+");
            var sessionValid = true;
            List<string> body = new List<string>();

            var path = $"api/v1/file/delete_file_chunks/{requestId}/{folder}/{SessionData.SessionKey}";

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, null))
            {
                string apiOutput = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - apiOutput: " + Censor.CensorSessionKeyResponse(apiOutput));
                var error = Convert.ToInt32(JObject.Parse(apiOutput)["error"]);
                if (error == 0)
                {
                    body.Add(JObject.Parse(apiOutput)["body"].ToString());
                    SessionData.SessionKey = JObject.Parse(apiOutput)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(apiOutput)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<List<string>, bool>(body, sessionValid);
        }

        public static async Task<bool> CheckDBStatus()
        {
            AsyncLoggerDebug("+");
            var path = "api/v1/login/get_db_status";

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };

            bool db = false;
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    db = Convert.ToBoolean(JObject.Parse(resultString)["db"]);
                }
                else if (error != 99)
                {
                    AsyncLoggerError(string.Format(" - ErrorCode: {0}", error));
                }
            }

            AsyncLoggerDebug("-");
            return db;
        }

        public static async Task<Tuple<string, bool>> GetWsGeCert()
        {
            AsyncLoggerDebug("+");
            var key = "";
            var sessionValid = true;
            string path = "api/v1/user/get_ws_cert";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    key = JObject.Parse(resultString)["body"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<string, bool>(key, sessionValid);
        }

        public static async Task<Tuple<string, bool>> GetWsNrCert()
        {
            AsyncLoggerDebug("+");
            var key = "";
            var sessionValid = true;
            string path = "api/v1/user/get_ws_nr_cert";
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apiData = new ApiData
            {
                SessionKey = SessionData.SessionKey
            };
            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apiData), Encoding.UTF8, "application/json");

            using (HttpResponseMessage response = await _client.PostAsync(path, httpContent))
            {
                string resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerDebug(" - resultString: " + Censor.CensorSessionKeyResponse(resultString));
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    key = JObject.Parse(resultString)["body"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                }
                else if (error != 99)
                {
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<string, bool>(key, sessionValid);
        }

        public static async Task<Tuple<bool, string, bool, bool>> v2CreateFileRequest(V2Request request)
        {
            AsyncLoggerDebug("+");
            string returnStr;
            var isSuccessful = false;
            var sessionValid = true;
            var createFailed = false;

            var path = "api/v1/request/v2_create_request";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apidata = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = request
            };

            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apidata), Encoding.UTF8, "application/json");

            using (var responseContent = await _client.PostAsync(path, httpContent))
            {
                var resultString = await responseContent.Content.ReadAsStringAsync();
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);

                if (error == 0)
                {
                    isSuccessful = true;
                    returnStr = JObject.Parse(resultString)["body"]["NewRequestId"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                    returnStr = JObject.Parse(resultString)["message"].ToString();
                }
                else if (error == 99)
                {
                    returnStr = JObject.Parse(resultString)["message"].ToString();
                }
                else if (error == 4)
                {
                    createFailed = true;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, createFailed: {1}", error, createFailed));
                    returnStr = "0";
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else
                {
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}", error));
                    returnStr = JObject.Parse(resultString)["message"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
            }

            AsyncLoggerDebug("-");
            return new Tuple<bool, string, bool, bool>(isSuccessful, returnStr, sessionValid, createFailed);
        }

        // call WS for new v2 flow
        public static async Task<Tuple<bool, bool, bool, string>> getAODownload(Request request)
        {
            AsyncLoggerDebug("+");

            bool isSuccessful = false;
            string returnStr = "";
            bool sessionValid = true;
            bool approveFailed = false;

            var path = "api/v1/file/ApproveRequestv2";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apidata = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = request
            };

            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apidata), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                AsyncLoggerInfo(string.Format(" - Msg: resultString: {0}", resultString));

                //converting JSON string into C# object
                var resultObj = JsonConvert.DeserializeObject<V2ao_download>(resultString);
                var error = Convert.ToInt32(JObject.Parse(resultString)["error"]);
                if (error == 0)
                {
                    isSuccessful = true;
                    returnStr = JObject.Parse(resultString)["body"]["responseObj"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();

                }
                else if (error == 1)
                {
                    sessionValid = false;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, sessionValid: {1}", error, sessionValid));
                    returnStr = JObject.Parse(resultString)["message"].ToString();

                }
                else if (error == 99)
                {
                    /*returnStr = JObject.Parse(resultString)["message"].ToString();*/
                }
                else if (error == 4)
                {
                    approveFailed = true;
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0}, createFailed: {1}", error, approveFailed));
                    returnStr = "0";
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                }
                else
                {
                    returnStr = JObject.Parse(resultString)["message"].ToString();
                    SessionData.SessionKey = JObject.Parse(resultString)["sessionkey"].ToString();
                    AsyncLoggerInfo(string.Format(" - Msg: errorCode: {0} - Message: {1}", error, returnStr));
                }

                return new Tuple<bool, bool, bool, string>(isSuccessful, sessionValid, approveFailed, returnStr);
            }
        }

        public static async Task<string> v2ApproveFileRequest(byte[] ao_sig, string requestcode)
        {
            AsyncLoggerDebug("+");
            var path = "v2/approve_file_request";

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionData.Token.access_token);

            var apidata = new ApiData
            {
                SessionKey = SessionData.SessionKey,
                Data = new
                {
                    signature = Convert.ToBase64String(ao_sig),
                    requestCode = requestcode
                }
            };

            HttpContent httpContent = new StringContent(JsonConvert.SerializeObject(apidata), Encoding.UTF8, "application/json");

            using (var response = await _client.PostAsync(path, httpContent))
            {
                var resultString = await response.Content.ReadAsStringAsync();
                return resultString;
            }

        }
    }
}
namespace Library.Models
{
    public class RequestAPIData
    {
        public string SessionKey { get; set; }
        public Request RequestFields { get; set; }
        public string SignedReqFields {get; set; }
    }
}
namespace Library.Models
{
    public class ApiData
    {
        public string SessionKey { get; set; }
        public object Data { get; set; }
        public HashAlgoEnum? HashAlgo { get; set; }
    }
}
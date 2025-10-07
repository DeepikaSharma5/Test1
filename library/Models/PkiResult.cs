namespace Library.Models
{
    public class PkiResult
    {
        public bool HasError { get; set; }
        public string ErrorMessage { get; set; }
        public byte[] Data { get; set; }
    }
}
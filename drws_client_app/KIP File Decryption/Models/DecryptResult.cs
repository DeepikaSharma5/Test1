namespace KIPFileDecryption.Models
{
    public class DecryptResult
    {
        public bool HasError { get; set; }
        public string ErrorMessage { get; set; }
        public byte[] DecryptedData { get; set; }
    }
}
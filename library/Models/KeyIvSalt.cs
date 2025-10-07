namespace Library.Models
{
    public class KeyIvSalt
    {
        public byte[] Key { get; set; }
        public byte[] Iv { get; set; }
        public byte[] Salt { get; set; }
    }
}
namespace Library.Models
{
    public class MetaData
    {
        public int FileId { get; set; }
        public int RequestId { get; set; }
        public string Name { get; set; }
        public double Size { get; set; } //in bytes
        public string FileHash { get; set; }
        public string NewFileHash { get; set; }
    }
}
namespace Library.Models
{
    public class FileObject
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public int RequestId { get; set; }
        public double Size { get; set; }
        public string PathAndName { get; set; }
    }
}
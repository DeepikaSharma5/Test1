namespace KIPFileDecryption.Models
{
    public class FileStatusFile
    {
        public string FileName { get; set; }
        public string StatusTitle { get; set; }
        public string Description { get; set; }
    }

    public enum FileStatus
    {
        QUEUED,
        INPROGRESS,
        COMPLETED,
        ERROR
    }
}
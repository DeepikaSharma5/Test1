using System.Collections.Generic;

namespace KIPFileDecryption.Models
{
    public class JobStatusFile
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public List<FileStatusFile> FileStatuses { get; set; }
    }

    public enum JobStatus
    {
        INITIALIZING,
        RUNNING,
        COMPLETED,
        ERROR
    }
}
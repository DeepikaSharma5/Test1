using System.Collections.Generic;

namespace Library.Models
{
    public class Utils
    {
        public string FileName { get; set; }
        public string TempFolder { get; set; }
        public int MaxFileSizeMB { get; set; }
        public List<string> FileParts { get; set; }
    }

    public struct SortedFile
    {
        public int FileOrder { get; set; }
        public string FileName { get; set; }
    }
}
using System.Collections.Generic;

namespace Library.Models
{
    public class FileHash
    {
        public string hash { get; set; }
        public List<string> fileChunks { get; set; }
        public string fileName { get; set; }
    }
}
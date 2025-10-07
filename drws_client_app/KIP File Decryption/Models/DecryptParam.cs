using KIPFileDecryption.View;

namespace KIPFileDecryption.Models
{
    public class DecryptParam
    {
        public string TempFolderPath { get; set; }
        public string ZipFilePath { get; set; }
        public string UserPin { get; set; }
        public bool MergeResult { get; set; }
        public IndeterminateProgressBar ProgressBar { get; set; }
        public string SelectedFolder { get; set; }
        public string Remark { get; set; }
    }
}
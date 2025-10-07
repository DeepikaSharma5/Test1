using KIPFileDecryption.Interface;
using Library;

namespace KIPFileDecryption.Models
{
    public class RequestDetailInput
    {
        public IMainWindow MainWindow { get; set; }
        public int RequestId { get; set; }
        public bool IsEditable { get; set; }
        public bool IsDownloadable { get; set; }
        public Role Role { get; set; }
        public bool IsFromRoApproved { get; set; }
        public bool IsFromRoPending { get; set; }
        public MainWindow Main { get; set; }
        public bool IsNewAOUI { get; set; }
        public bool IsOldAOUI { get; set; }
        public bool IsNewROUI { get; set; }
        public bool IsEmailFlow { get; set; }
    }
}

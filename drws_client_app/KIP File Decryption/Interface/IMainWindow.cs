using Library;

namespace KIPFileDecryption.Interface
{
    public interface IMainWindow
    {
        void SwitchDetailedPage(int requestId, bool isEditable, bool isDownloadable, Role role, bool isFromRoApproved, bool isFromRoPending, bool isNewAOUI, bool isOldAOUI, bool isNewROUI, bool isEmailFlow);

        void ReloadOrBackPage();

        void NewRequestPage();

        void BlurBackground();

        void CancelBlurBackground();
    }
}
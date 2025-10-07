using System;

namespace KIPFileDecryption.Enums
{
    public enum Menu
    {
        RequestStatus,
        RORequestHistory,
        ApproveRequest,
        AORequestHistory
    }

    public static class MenuExtensions
    {
        public static string Display(this Menu menu)
        {
            switch (menu)
            {
                case Menu.RequestStatus:
                    return "Submit Request";

                case Menu.RORequestHistory:
                    return "Request History";

                case Menu.ApproveRequest:
                    return "Approve Request";

                case Menu.AORequestHistory:
                    return "Approval History";

                default:
                    throw new ArgumentOutOfRangeException(nameof(menu), menu, null);
            }
        }
    }
}
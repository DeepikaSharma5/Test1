using System;
using System.Collections.Generic;
using System.Linq;

namespace Library
{
    public static class EnumHelper
    {
        public static string GetStatusString(this Status status)
        {
            string stat = "";
            switch (status)
            {
                case Status.Approved:
                    stat = "AO Approved";
                    break;

                case Status.Rejected:
                    stat = "AO Rejected";
                    break;

                case Status.Pending:
                    stat = "Pending AO Approval";
                    break;

                case Status.Closed:
                    stat = "Closed";
                    break;

                case Status.Expired:
                    stat = "Expired";
                    break;

                case Status.Cancelled:
                    stat = "RO Cancelled";
                    break;
            }

            return stat;
        }

        public static Status GetStatusEnum(this string status)
        {
            Status stat = 0;
            switch (status)
            {
                case "AO Approved":
                    stat = Status.Approved;
                    break;

                case "AO Rejected":
                    stat = Status.Rejected;
                    break;

                case "Pending AO Approval":
                    stat = Status.Pending;
                    break;

                case "Closed":
                    stat = Status.Closed;
                    break;

                case "Expired":
                    stat = Status.Expired;
                    break;

                case "RO Cancelled":
                    stat = Status.Cancelled;
                    break;
            }

            return stat;
        }

        private static string[] GetStatusStrings()
        {
            var result = new List<string>();
            foreach (Status status in (Status[])Enum.GetValues(typeof(Status)))
            {
                result.Add(status.GetStatusString());
            }

            return result.ToArray();
        }

        public static Status[] SearchStatus(string search)
        {
            var strings = GetStatusStrings();
            var result = strings.Where(x => x.ToLower().Contains(search.ToLower())).Select(x => x.GetStatusEnum())
                .ToArray();
            return result;
        }

        public static Network GetNetwork(string network)
        {
            var nw = (Network)Enum.Parse(typeof(Network), network);

            return nw;
        }
    }
}
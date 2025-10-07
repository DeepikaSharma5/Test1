using System;

namespace Library.Models
{
    public class SessionToken
    {
        public int UserId { get; set; }
        public string SessionKey { get; set; }
        public DateTime SessionExpiry { get; set; }
    }
}
using System;

namespace Library.Models
{
    public class UserAs
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}
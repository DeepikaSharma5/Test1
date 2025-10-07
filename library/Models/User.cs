namespace Library.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string AccountName { get; set; } // SamAccountName
        public string Upn { get; set; } // UserPrincipalName
        public string Email { get; set; }
        public string Key { get; set; }
        public bool IsApprover { get; set; }
        public bool IsRequester { get; set; }
        public bool IsAdmin { get; set; }
        public string Nric { get; set; }
        public string Unit { get; set; }
        public string Rank { get; set; }
        public string Status { get; set; }
        public string Description { get; set; }
        public string UnitFirst { get; set; } //extensionAttribute3
        public int VvipLevel { get; set; }
    }
}
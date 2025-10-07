namespace Library.Models
{
    public class AdUser
    {
        public string UserName { get; set; } //cn
        public string UniqueIdentifier { get; set; } //userPrincipalName
        public string Email { get; set; } //mail
        public string Nric { get; set; } //ipPhone/employeeID
        public string Rank { get; set; } //adminDescription
        public string DisplayName { get; set; } //displayName
        public string AccountName { get; set; } //samAccoutName
        public string Appointment { get; set; } //title
        public string UnitFirst { get; set; } //extensionAttribute3
        public string UnitSecond { get; set; } //extensionAttribute7
        public string UnitThird { get; set; } //otherPager
        public bool Status { get; set; }
        public string Description { get; set; }
    }
}
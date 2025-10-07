namespace Library.Models
{
    public class Destination
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        public string DisplayName { get; set; }
        public bool IsDeleted { get; set; }
        public bool IsOthers { get; set; }
        public bool IsSelected { get; set; }
    }
}
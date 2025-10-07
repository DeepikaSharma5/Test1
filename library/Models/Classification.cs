namespace Library.Models
{
    public class Classification
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        public string DisplayName { get; set; }
        public bool IsDeleted { get; set; }
    }
}
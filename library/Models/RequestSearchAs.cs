using System;

namespace Library.Models
{
    public class RequestSearchAs
    {
        public string SearchString { get; set; }
        public DateTime FromDateCreated { get; set; }
        public DateTime ToDateCreated { get; set; }
        public DateTime FromDateUpdated { get; set; }
        public DateTime ToDateUpdated { get; set; }
    }
}
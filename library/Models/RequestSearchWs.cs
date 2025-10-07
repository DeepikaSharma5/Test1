using System;

namespace Library.Models
{
    public class RequestSearchWs
    {
        public int Id { get; set; }
        public string SearchString { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
    }
}
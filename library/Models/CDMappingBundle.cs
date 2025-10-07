using System.Collections.Generic;

namespace Library.Models
{
    public class CDMappingBundle
    {
        public List<Classification> classification { get; set; }
        public List<Destination> destination { get; set; }
        public List<Sensitivity> sensitivity { get; set; }
    }
}
using System.Collections.Generic;

namespace Library.Models
{
    public class MappingDetails
    {
        public List<Sensitivity> Sensitivities { get; set; }
        public List<Classification> Classifications { get; set; }
        public List<Destination> Destinations { get; set; }
        public List<CDMappings> CdMappings { get; set; }
    }
}
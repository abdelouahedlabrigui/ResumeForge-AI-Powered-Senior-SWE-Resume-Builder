using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models
{
    public class ParsedJobRequirements
    {
        public List<ParsedRequirment> HardSkills { get; set; } = new();
        public List<ParsedRequirment> SoftSkills { get; set; } = new();
        public List<ParsedRequirment> Tools { get; set; } = new();
        public List<ParsedRequirment> Education { get; set; } = new();
        public List<ParsedRequirment> Experience { get; set; } = new();
        public List<ParsedRequirment> Certifications { get; set; } = new();
        public ParsedPersona? Persona { get; set; }
    }
}
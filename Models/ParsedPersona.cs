using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models
{
    public class ParsedPersona
    {
        public string Tone { get; set; } = string.Empty;
        public string? PrimaryMission { get; set; }
        public string[] CompanyValues { get; set; } = Array.Empty<string>();
        public string[] ImplicitPriorities { get; set; } = Array.Empty<string>();
        public string? IdealCandidateSummary { get; set; }
    }
}
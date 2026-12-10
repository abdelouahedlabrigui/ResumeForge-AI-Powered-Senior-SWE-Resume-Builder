using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models
{
    public class JobAnalysisViewModel
    {
        public JobOffer JobOffer { get; set; } = null!;
        public JobPersona? Persona { get; set; }
        public List<JobRequirement> Requirements { get; set; } = new();
        public MatchResult? MatchResult { get; set; }
        public List<MatchResult> MatchResults { get; set; } = new();
        public UserProfile? UserProfile { get; set; }
    }
}
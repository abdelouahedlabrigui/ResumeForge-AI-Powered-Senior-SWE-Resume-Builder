using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class LlmAssessmentResult
    {
        public int SummaryScore { get; set; }
        public int ExperienceScore { get; set; }
        public int EducationScore { get; set; }
        public int SkillsScore { get; set; }
        public int OverallScore { get; set; }
        public string SummaryFeedback { get; set; } = string.Empty;
        public string ExperienceFeedback { get; set; } = string.Empty;
        public string EducationFeedback { get; set; } = string.Empty;
        public string SkillsFeedback { get; set; } = string.Empty;
        public string GeneralRecommendations { get; set; } = string.Empty;
        public string AtsFeedback { get; set; } = string.Empty;
        public string MissingKeywords { get; set; } = string.Empty;
    }
}
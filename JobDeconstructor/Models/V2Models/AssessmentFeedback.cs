using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class AssessmentFeedback
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey("Resume")]
        public int ResumeId { get; set; }
        public V2Resume? Resume { get; set; }
        public string Provider { get; set; } = "Ollama";
        public int SummaryScore { get; set; }
        public int ExperienceScore { get; set; }
        public int EducationScore { get; set; }
        public int SkillsScore { get; set; }
        public int OverallScore { get; set; }

        // Feedback text
        public string SummaryFeedback { get; set; } = string.Empty;
        public string ExperienceFeedback { get; set; } = string.Empty;
        public string EducationFeedback { get; set; } = string.Empty;
        public string SkillsFeedback { get; set; } = string.Empty;
        public string GeneralRecommendations { get; set; } = string.Empty;

        // ATS hints
        public string AtsFeedback { get; set; } = string.Empty;
        public string MissingKeywords { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int Iteration { get; set; } = 1;
    }
}
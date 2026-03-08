using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    [Table("match_results")]
    public class MatchResult
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid JobId { get; set; }
        public Guid UserProfileId { get; set; }

        public float OverallScore { get; set; }
        public float HardSkillScore { get; set; }
        public float SoftSkillScore { get; set; }
        public float EducationScore { get; set; }
        public float ExperienceScore { get; set; }

        public string? MatchDetails { get; set; }
        public string? LlmFeedback { get; set; }
        public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(JobId))] public JobOffer JobOffer { get; set; } = null!;
        [ForeignKey(nameof(UserProfileId))] public UserProfile UserProfile { get; set; } = null!;
        
    }
}
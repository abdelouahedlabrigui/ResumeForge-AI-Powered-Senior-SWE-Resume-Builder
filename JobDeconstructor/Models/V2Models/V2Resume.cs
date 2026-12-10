using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class V2Resume
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        public string? Phone { get; set; }

        public string? Location { get; set; }

        [Url]
        public string? LinkedInUrl { get; set; }

        [Url]
        public string? GitHubUrl { get; set; }

        [Url]
        public string? PortfolioUrl { get; set; }

        public string? ProfileImagePath { get; set; }

        [Required]
        public string ProfessionalSummary { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Overall improvement score (0-100)
        public int? OverallScore { get; set; }

        public ICollection<V2WorkExperience> V2WorkExperiences { get; set; } = new List<V2WorkExperience>();
        public ICollection<V2Education> V2Educations { get; set; } = new List<V2Education>();
        public ICollection<V2Skill> V2Skills { get; set; } = new List<V2Skill>();
        public ICollection<V2Certification> V2Certifications { get; set; } = new List<V2Certification>();
        public ICollection<V2Reference> V2References { get; set; } = new List<V2Reference>();
        public ICollection<V2Project> V2Projects { get; set; } = new List<V2Project>();
        public ICollection<V2Language> V2Languages { get; set; } = new List<V2Language>();
        public ICollection<V2Interest> V2Interests { get; set; } = new List<V2Interest>();
        public ICollection<V2DesiredPosition> V2DesiredPositions { get; set; } = new List<V2DesiredPosition>();
        public ICollection<AssessmentFeedback> V2AssessmentFeedbacks { get; set; } = new List<AssessmentFeedback>();
    }
}
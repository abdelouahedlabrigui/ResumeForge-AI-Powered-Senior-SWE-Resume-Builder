using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    public class UserProfile
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();
        [Required, MaxLength(100)] public string FirstName { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string LastName { get; set; } = string.Empty;
        [MaxLength(200)] public string? Email { get; set; }
        [MaxLength(50)] public string? Phone { get; set; }
        [MaxLength(200)] public string? Location { get; set; }
        [MaxLength(200)] public string? LinkedInUrl { get; set; }
        [MaxLength(200)] public string? PortfolioUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<WorkExperience> Experiences { get; set; } = new List<WorkExperience>();
        public ICollection<Education> Educations { get; set; } = new List<Education>();
        public ICollection<Skill> Skills { get; set; } = new List<Skill>();
        public ICollection<Certification> Certifications { get; set; } = new List<Certification>();
        public ICollection<Language> Languages { get; set; } = new List<Language>();
        public ICollection<Interest> Interests { get; set; } = new List<Interest>();
        public ICollection<DesiredPosition> DesiredPositions { get; set; } = new List<DesiredPosition>();
        public ICollection<Project> Projects { get; set; } = new List<Project>();
    }
}
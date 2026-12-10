using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    public class Skill
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserProfileId { get; set; }

        [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
        [MaxLength(50)] public string Category { get; set; } = "Technical"; // Technical, Soft, Tool, Framework...
        [MaxLength(50)] public string? Proficiency { get; set; } // Beginner / Intermediate / Expert
        public int YearsOfExperience { get; set; }

        [ForeignKey(nameof(UserProfileId))]
        public UserProfile UserProfile { get; set; } = null!;
    }
}
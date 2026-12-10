using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    public class Education
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserProfileId { get; set; }

        [Required, MaxLength(200)] public string Institution { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string Degree      { get; set; } = string.Empty;  // e.g. "Bachelor of Science"
        [MaxLength(150)]           public string? FieldOfStudy { get; set; }
        [MaxLength(10)]            public string? GPA         { get; set; }
        public int?  StartYear { get; set; }
        public int?  EndYear   { get; set; }
        public string? Description { get; set; }

        [ForeignKey(nameof(UserProfileId))]
        public UserProfile UserProfile { get; set; } = null!;
    }
}
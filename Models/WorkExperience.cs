using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    public class WorkExperience
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserProfileId { get; set; }

        [Required, MaxLength(150)] public string JobTitle { get; set; } = string.Empty;
        [Required, MaxLength(150)] public string Company { get; set; } = string.Empty;
        [MaxLength(100)] public string? Location { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsCurrent { get; set; }
        public string? Description { get; set; }
        [MaxLength(50)] public string? EmploymentType { get; set; }

        [ForeignKey(nameof(UserProfileId))]
        public UserProfile UserProfile { get; set; } = null!;
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    public class DesiredPosition
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserProfileId { get; set; }

        [Required, MaxLength(150)] public string Title { get; set; } = string.Empty;
        [MaxLength(100)] public string? Industry { get; set; }
        [MaxLength(50)] public string? EmploymentType { get; set; } // Full-time / Remote / Hybrid
        [MaxLength(100)] public string? ExpectedSalary { get; set; }
        [MaxLength(300)] public string? CareerObjective { get; set; }

        [ForeignKey(nameof(UserProfileId))]
        public UserProfile UserProfile { get; set; } = null!;
    }
}
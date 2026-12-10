using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class V2WorkExperience
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey("Resume")]
        public int ResumeId { get; set; }
        public V2Resume? Resume { get; set; }
        [Required]
        public string CompanyName { get; set; } = string.Empty;
        [Required]
        public string JobTitle { get; set; } = string.Empty;
        public string? Location { get; set; }
        public string? EmploymentType { get; set; }
        [Required]
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsCurrent { get; set; }
        [Required]
        public string Responsibilities { get; set; } = string.Empty;
        public string? Achievements { get; set; } // Quantified wins
        public int DisplayOrder { get; set; }
    }
}
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class V2Education
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey("Resume")]
        public int ResumeId { get; set; }
        public V2Resume? Resume { get; set; }
        [Required]
        public string InstitutionName { get; set; } = string.Empty;
        [Required]
        public string Degree { get; set; } = string.Empty;
        public string? Major { get; set; }
        public int? StartYear { get; set; }
        public int? GraduationYear { get; set; }
        public string? GPA { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }
}
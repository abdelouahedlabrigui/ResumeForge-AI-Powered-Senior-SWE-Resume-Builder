using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobDeconstructor.Models.V2Models
{
    public class V2DesiredPosition
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey(nameof(Resume))]
        public int ResumeId { get; set; }
        public V2Resume? Resume { get; set; }
        [Required]
        public string Title { get; set; } = string.Empty;
        public string? Industry { get; set; }
        public string? EmploymentType { get; set; }
        public string? ExpectedSalary { get; set; }
        public string? CareerObjective { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobDeconstructor.Models.V2Models
{
    public class V2Language
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey(nameof(Resume))]
        public int ResumeId { get; set; }
        public V2Resume? Resume { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;
        [Required]
        public string Proficiency { get; set; } = "Conversational";
    }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobDeconstructor.Models.V2Models
{
    public class V2Project
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey(nameof(Resume))]
        public int ResumeId { get; set; }
        public V2Resume? Resume { get; set; }
        [Required]
        public string ProjectName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? RepositoryUrl { get; set; }
        public string? SourceFileName { get; set; }
        public string? MarkdownContent { get; set; }
        public int DisplayOrder { get; set; }
    }
}

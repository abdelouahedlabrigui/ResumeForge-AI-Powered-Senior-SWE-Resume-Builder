using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobDeconstructor.Models
{
    public class Project
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int ProjectId { get; set; }

        [Required, MaxLength(200)]
        public string ProjectName { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [MaxLength(500)]
        public string? RepositoryUrl { get; set; }

        [MaxLength(255)]
        public string? SourceFileName { get; set; }

        public string? MarkdownContent { get; set; }

        public DateTime? CreatedAt { get; set; }

        public ICollection<UserProfile> UserProfiles { get; set; } = new List<UserProfile>();
    }
}

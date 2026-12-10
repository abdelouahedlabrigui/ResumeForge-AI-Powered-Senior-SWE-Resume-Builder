using System.Text.Json.Serialization;

namespace JobDeconstructor.Models
{
    public class ProjectDashboardViewModel
    {
        public List<ProjectApiProject> Projects { get; set; } = new();
        public List<UserProfile> Profiles { get; set; } = new();
        public UserProfile? Profile { get; set; }
        public Guid? UserProfileId { get; set; }
        public HashSet<int> AssignedProjectIds { get; set; } = new();
        public string? StatusMessage { get; set; }
        public bool ProjectServiceAvailable { get; set; } = true;
        public string? ErrorMessage { get; set; }
    }

    public class ProjectApiProject
    {
        [JsonPropertyName("project_id")]
        public int ProjectId { get; set; }

        [JsonPropertyName("project_name")]
        public string ProjectName { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("repository_url")]
        public string? RepositoryUrl { get; set; }

        [JsonPropertyName("source_file_name")]
        public string? SourceFileName { get; set; }

        [JsonPropertyName("raw_content")]
        public string? RawContent { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime? CreatedAt { get; set; }

        [JsonPropertyName("markdown_file")]
        public ProjectMarkdownFile? MarkdownFile { get; set; }

        public string? MarkdownContent =>
            !string.IsNullOrWhiteSpace(RawContent) ? RawContent : MarkdownFile?.RawContent;

        [JsonPropertyName("experiences")]
        public List<ProjectExperience> Experiences { get; set; } = new();

        [JsonPropertyName("outcomes")]
        public List<ProjectOutcome> Outcomes { get; set; } = new();

        [JsonPropertyName("skills")]
        public List<ProjectSkill> Skills { get; set; } = new();
    }

    public class ProjectMarkdownFile
    {
        [JsonPropertyName("filename")]
        public string? Filename { get; set; }

        [JsonPropertyName("raw_content")]
        public string? RawContent { get; set; }
    }

    public class ProjectExperience
    {
        [JsonPropertyName("description_text")]
        public string? DescriptionText { get; set; }

        [JsonPropertyName("impact_score")]
        public decimal? ImpactScore { get; set; }
    }

    public class ProjectOutcome
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }

    public class ProjectSkill
    {
        [JsonPropertyName("skill_name")]
        public string? SkillName { get; set; }

        [JsonPropertyName("category")]
        public string? Category { get; set; }
    }
}

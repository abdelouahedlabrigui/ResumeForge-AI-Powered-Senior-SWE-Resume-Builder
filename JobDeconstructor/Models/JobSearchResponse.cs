using System.Text.Json.Serialization;

namespace JobDeconstructor.Models
{
    public class JobSearchResponse
    {
        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("total_results")]
        public int TotalResults { get; set; }

        [JsonPropertyName("jobs")]
        public List<JobSearchResult> Jobs { get; set; } = new();
    }

    public class JobSearchResult
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("company_name")]
        public string? CompanyName { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("schedule_type")]
        public string? ScheduleType { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}

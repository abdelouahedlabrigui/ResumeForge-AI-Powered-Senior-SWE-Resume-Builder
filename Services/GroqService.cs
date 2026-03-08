using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobDeconstructor.Models.V2Models;
using System.Text.Json;
using System.Net.Http.Headers;

namespace JobDeconstructor.Services
{
    public interface IGroqService
    {
        Task<LlmAssessmentResult> AssessResumeAsync(V2Resume resume);
    }
    public class GroqService : IGroqService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly ILogger<GroqService> _logger;

        public GroqService(IHttpClientFactory factory, IConfiguration config, ILogger<GroqService> logger)
        {
            _http = factory.CreateClient("Groq");
            _config = config;
            _logger = logger;
        }

        public async Task<LlmAssessmentResult> AssessResumeAsync(V2Resume resume)
        {
            var apiKey = _config["LLMSettings:GroqApiKey"];
            var model  = _config["LLMSettings:GroqModel"] ?? "llama3-70b-8192";

            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            var prompt = BuildPrompt(resume);

            var payload = new
            {
                model,
                messages = new[]
                {
                    new { role = "system", content = SYSTEM_PROMPT },
                    new { role = "user",   content = prompt }
                },
                temperature = 0.3,
                max_tokens  = 2000
            };

            var json    = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _http.PostAsync("https://api.groq.com/openai/v1/chat/completions", content);
            response.EnsureSuccessStatusCode();

            var body   = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<JsonElement>(body);
            var text   = result
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content").GetString() ?? "";

            return ParseAssessment(text);
        }

        private static string BuildPrompt(V2Resume resume)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"CANDIDATE: {resume.FullName}");
            sb.AppendLine($"SUMMARY: {resume.ProfessionalSummary}");

            sb.AppendLine("\nWORK EXPERIENCE:");
            foreach (var w in resume.V2WorkExperiences.OrderBy(x => x.DisplayOrder))
            {
                sb.AppendLine($"- {w.JobTitle} @ {w.CompanyName} ({w.StartDate:MMM yyyy} – {(w.IsCurrent ? "Present" : w.EndDate?.ToString("MMM yyyy"))})");
                sb.AppendLine($"  Responsibilities: {w.Responsibilities}");
                if (!string.IsNullOrEmpty(w.Achievements))
                    sb.AppendLine($"  Achievements: {w.Achievements}");
            }

            sb.AppendLine("\nEDUCATION:");
            foreach (var e in resume.V2Educations)
                sb.AppendLine($"- {e.Degree} in {e.Major} from {e.InstitutionName} ({e.GraduationYear})");

            sb.AppendLine("\nSKILLS:");
            foreach (var s in resume.V2Skills)
                sb.AppendLine($"- {s.Name} ({s.Category}, {s.Proficiency})");

            sb.AppendLine("\nCERTIFICATIONS:");
            foreach (var c in resume.V2Certifications)
                sb.AppendLine($"- {c.Name} ({c.IssuingOrganization}, {c.DateObtained?.Year})");

            return sb.ToString();
        }

        private static LlmAssessmentResult ParseAssessment(string text)
        {
            // Expect JSON block in the response
            var startIdx = text.IndexOf('{');
            var endIdx   = text.LastIndexOf('}');
            if (startIdx >= 0 && endIdx > startIdx)
            {
                try
                {
                    var jsonPart = text[startIdx..(endIdx + 1)];
                    return JsonSerializer.Deserialize<LlmAssessmentResult>(jsonPart,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        ?? new LlmAssessmentResult();
                }
                catch { /* fallback below */ }
            }

            return new LlmAssessmentResult
            {
                SummaryScore        = 5,
                ExperienceScore     = 5,
                EducationScore      = 5,
                SkillsScore         = 5,
                OverallScore        = 5,
                GeneralRecommendations = text
            };
        }

        private const string SYSTEM_PROMPT = @"
You are an expert technical recruiter and resume coach specializing in senior software engineers.
Analyze the provided resume and return ONLY a valid JSON object with the following structure:
{
  ""summaryScore"": <int 0-10>,
  ""experienceScore"": <int 0-10>,
  ""educationScore"": <int 0-10>,
  ""skillsScore"": <int 0-10>,
  ""overallScore"": <int 0-10>,
  ""summaryFeedback"": ""<actionable feedback string>"",
  ""experienceFeedback"": ""<actionable feedback string>"",
  ""educationFeedback"": ""<actionable feedback string>"",
  ""skillsFeedback"": ""<actionable feedback string>"",
  ""generalRecommendations"": ""<3-5 bullet points separated by newlines>"",
  ""atsFeedback"": ""<ATS optimization tips>"",
  ""missingKeywords"": ""<comma-separated list of missing tech keywords for senior SWE roles>""
}
Focus on: ATS compatibility, impact quantification, STAR method, startup-friendly framing, and tech keyword density.";
    }
}
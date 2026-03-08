using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using JobDeconstructor.Models.V2Models;

namespace JobDeconstructor.Services
{
    public interface IV2OllamaService
    {
        Task<LlmAssessmentResult> CritiqueResumeAsync(V2Resume resume, int iteration);
        Task<string> GetImprovementSuggestionsAsync(string section, string content, string previousFeedback);
    }
    public class V2OllamaService : IV2OllamaService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly ILogger<V2OllamaService> _logger;

        public V2OllamaService(IHttpClientFactory factory, IConfiguration config, ILogger<V2OllamaService> logger)
        {
            _http   = factory.CreateClient("Ollama");
            _config = config;
            _logger = logger;
        }

        public async Task<LlmAssessmentResult> CritiqueResumeAsync(V2Resume resume, int iteration)
        {
            var baseUrl = _config["LLMSettings:OllamaBaseUrl"] ?? "http://localhost:11434";
            var model   = _config["LLMSettings:OllamaModel"] ?? "qwen3:0.6b";

            var prompt = BuildCritiquePrompt(resume, iteration);

            var payload = new
            {
                model,
                prompt,
                system = CRITIQUE_SYSTEM_PROMPT,
                stream = false,
                options = new { temperature = 0.4, num_predict = 2000 }
            };

            var json    = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _http.PostAsync($"{baseUrl}/api/generate", content);
                response.EnsureSuccessStatusCode();

                var body   = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<JsonElement>(body);
                var text   = result.GetProperty("response").GetString() ?? "";

                return ParseAssessment(text, iteration);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ollama service error");
                return new LlmAssessmentResult
                {
                    OverallScore           = 0,
                    GeneralRecommendations = $"Ollama service unavailable: {ex.Message}. Please ensure Ollama is running at {baseUrl}."
                };
            }
        }

        public async Task<string> GetImprovementSuggestionsAsync(string section, string content, string previousFeedback)
        {
            var baseUrl = _config["LLMSettings:OllamaBaseUrl"] ?? "http://localhost:11434";
            var model   = _config["LLMSettings:OllamaModel"] ?? "llama3";

            var prompt = $@"
Previous feedback on the {section} section: {previousFeedback}

Current content:
{content}

Provide 3 specific, concrete improvements to make this {section} section stronger for a Senior Software Engineer resume targeting tech startups. Format each improvement as: [IMPROVEMENT N]: <suggestion>
";

            var payload = new { model, prompt, stream = false };
            var json    = JsonSerializer.Serialize(payload);
            var resp    = await _http.PostAsync($"{baseUrl}/api/generate",
                              new StringContent(json, Encoding.UTF8, "application/json"));

            if (!resp.IsSuccessStatusCode) return "Ollama unavailable.";

            var body   = await resp.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<JsonElement>(body);
            return result.GetProperty("response").GetString() ?? "";
        }

        private static string BuildCritiquePrompt(V2Resume resume, int iteration)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"ITERATION: {iteration}");
            sb.AppendLine($"Candidate: {resume.FullName}");
            sb.AppendLine($"Summary: {resume.ProfessionalSummary}");

            sb.AppendLine("\nExperiences:");
            foreach (var w in resume.V2WorkExperiences.OrderBy(x => x.DisplayOrder))
                sb.AppendLine($"- {w.JobTitle} @ {w.CompanyName}: {w.Responsibilities}");

            sb.AppendLine("\nSkills: " + string.Join(", ", resume.V2Skills.Select(s => s.Name)));
            sb.AppendLine("Certs:  " + string.Join(", ", resume.V2Certifications.Select(c => c.Name)));

            // Include previous feedback if exists
            if (resume.V2AssessmentFeedbacks.Any())
            {
                var prev = resume.V2AssessmentFeedbacks.OrderByDescending(a => a.Iteration).First();
                sb.AppendLine($"\nPREVIOUS FEEDBACK (Score {prev.OverallScore}/10):");
                sb.AppendLine(prev.GeneralRecommendations);
            }

            return sb.ToString();
        }

        private static LlmAssessmentResult ParseAssessment(string text, int iteration)
        {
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
                catch { /* fallback */ }
            }

            return new LlmAssessmentResult
            {
                SummaryScore           = 5,
                ExperienceScore        = 5,
                EducationScore         = 5,
                SkillsScore            = 5,
                OverallScore           = 5,
                GeneralRecommendations = text
            };
        }

        private const string CRITIQUE_SYSTEM_PROMPT = @"
You are an expert resume critic focused on senior software engineering resumes for fast-growing tech startups.
Be direct, actionable, and iteratively improve each critique based on previous feedback.
Return ONLY valid JSON matching this schema:
{
  ""summaryScore"": <int 0-10>,
  ""experienceScore"": <int 0-10>,
  ""educationScore"": <int 0-10>,
  ""skillsScore"": <int 0-10>,
  ""overallScore"": <int 0-10>,
  ""summaryFeedback"": ""..."",
  ""experienceFeedback"": ""..."",
  ""educationFeedback"": ""..."",
  ""skillsFeedback"": ""..."",
  ""generalRecommendations"": ""..."",
  ""atsFeedback"": ""..."",
  ""missingKeywords"": ""...""
}";
    }
}
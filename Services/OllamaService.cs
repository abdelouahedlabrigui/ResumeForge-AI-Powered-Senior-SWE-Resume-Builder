using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobDeconstructor.Models;
using Newtonsoft.Json;

namespace JobDeconstructor.Services
{
    public class OllamaService
    {
        private readonly HttpClient _http;
        private readonly ILogger<OllamaService> _log;
        private readonly string _baseUrl;
        private readonly string _groqApiKey;
        private readonly string _groqModel;

        public OllamaService(HttpClient http, IConfiguration config, ILogger<OllamaService> log)
        {
            _http = http;
            _log = log;
            _baseUrl = config["Ollama:BaseUrl"] ?? "http://localhost:11434";
            _groqApiKey = config["LLMSettings:GroqApiKey"] ?? "";
            _groqModel = config["LLMSettings:GroqModel"] ?? "";
        }

        // 1. JOB OFFER PARSER -> structure JSON
        public async Task<ParsedJobRequirements?> ParseJobOfferAsync(string jobOfferText, string model = "qwen3:0.6n")
        {
            var systemPrompt = """
                You are a Functional Parser specialized in job description analysis.
                Your task is to deconstruct a raw job description into a precise, structured JSON object.
                Follow these rules strictly:
                    - Separate Hard Skill (languages, frameowrkds, databases) from Soft Skills (leadership, communication).
                    - Identify Tools (Saas, DevOps Tools, platforms) separately.
                    - Extract Experience thresholds (years, industries).
                    - Extract Certifications.
                    - For each requirement assign importance_weight (0.-0-1.0) based on emphasis in the text.
                      Signals of high weight: words like "required", "must", "essential", "5+ years".
                      Signals of low weight: "preferred", "nice to have", "bonus".
                    - is_mandatory = true only for hard "required" items.
                    - For the persona section infer:
                      tone: e.g. "Startup/Fast-paced", "Corporate/Formal", "Research-oriented"
                      primary_mission: one sentence on WHY this role exists.
                      company_values: array of cultural keywords.
                      implicit_priorities: e.g. ['speed over process', 'ownership mindset'].
                      ideal_candidate_summary: 2-3 sentences describing the ideal hire.
                    - Return ONLY valid JSON. No markdown, no explanation, no trailing text.
            """;

            var userPrompt = """
                Parse this job description and return the JSON object:

                -- JOB DESCRIPTION START --
                """ + jobOfferText + """
                -- JOB DESCRIPTION END --

                Required JSON structure:
                {{
                  "HardSkills":     [{{ "Name":"", "ImportanceWeight":0.9, "IsMandatory":true,  "Context":"" }}],
                  "SoftSkills":     [{{ "Name":"", "ImportanceWeight":0.7, "IsMandatory":false, "Context":"" }}],
                  "Tools":          [{{ "Name":"", "ImportanceWeight":0.8, "IsMandatory":false, "Context":"" }}],
                  "Education":      [{{ "Name":"", "ImportanceWeight":0.6, "IsMandatory":true,  "Context":"" }}],
                  "Experience":     [{{ "Name":"", "ImportanceWeight":0.8, "IsMandatory":true,  "Context":"" }}],
                  "Certifications": [{{ "Name":"", "ImportanceWeight":0.5, "IsMandatory":false, "Context":"" }}],
                  "Persona": {{
                    "Tone": "",
                    "PrimaryMission": "",
                    "CompanyValues": [],
                    "ImplicitPriorities": [],
                    "IdealCandidateSummary": ""
                  }}
                }}
            """;

            var rawJson = await CallOllamaAsync(model, systemPrompt, userPrompt);
            if (rawJson == null) return null;

            try
            {
                // Strip any accidental markdown fences
                rawJson = rawJson.Trim();
                if (rawJson.StartsWith("```")) rawJson = rawJson[(rawJson.IndexOf("\n") + 1)..];
                if (rawJson.EndsWith("```")) rawJson = rawJson[..rawJson.LastIndexOf("```")];

                return JsonConvert.DeserializeObject<ParsedJobRequirements>(rawJson);
            }
            catch (System.Exception ex)
            {
                _log.LogError(ex, "Failed to deserialize LLM JSON. Raw output:\n{Raw}", rawJson);
                return null;
            }
        }

        // 2. RESUME SECTION FEEDBACK
        public async Task<LlmFeedbackResponse> GetResumeFeedbackAsync(
            UserProfile profile, List<string> sections, JobOffer? targetJob, string model = "qwen3:0.6b")
        {
            var systemPrompt = """
                You are an expert career coach and resume writer.
                Analyze the provided resume sections and give actionable, specific feedback.
                If a job description is provided, tailor the feedback to that role.
                Structure your response a:
                    ## Strengths
                    ## Areas for Improvement
                    ## Specific Recommendations
                    ## Tone Alignment (if job provided)
                Be concise, professional, and encouraging.
            """;

            var resumeSnippet = BuildResumeSnippet(profile, sections);
            var jobSnippet = targetJob != null  
                ? $"\n\n## Target Role\n**{targetJob.Role}** at **{targetJob.Company}**\n{targetJob.FullOffer}..."
                : string.Empty;

            var userPrompt = $"Please review the following resume sections:{jobSnippet}\n\n## Resume\n{resumeSnippet}";

            var feedback = await CallOllamaAsync(model, systemPrompt, userPrompt);
            return new LlmFeedbackResponse
            {
                Success = feedback != null,
                Feedback = feedback ?? "LLM didn't return a response",
                Model = model,
                Error = feedback == null ? "No response from Ollama. Is it running?" : null
            };
        }

        public async Task<string> GenerateMatchNarrativeAsync(MatchResult match, UserProfile profile, JobOffer job, string model = "qwen3:0.6b")
        {
            var systemPrompt = """
                You are a resume-job matching assistant.
                Given a candidate's match scores and profile, write 3-4 sentences:
                    1. Overall assessment.
                    2. Strongest alignment points.
                    3. Key gaps to address.
                    4. One concrete action item to improve the match.
                Be specific and data-driven. Use the score values provided.
            """;

            var userPrompt = $"""
                Candidate: {profile.FirstName} {profile.LastName}
                Target Role: {job.Role} at {job.Company}

                Match Scores:
                    - Overall:      {match.OverallScore:P0}
                    - Hard Skills   {match.HardSkillScore:P0}
                    - Soft Skills:  {match.SoftSkillScore:P0}
                    - Education:    {match.EducationScore:P0}
                    - Experience:   {match.ExperienceScore:P0}

                Match Details (JSON): {match.MatchDetails}
            """;

            return await CallOllamaAsync(model, systemPrompt, userPrompt) ?? "";
        }

        private static string BuildResumeSnippet(UserProfile p, List<string> sections)
        {
            var sb = new StringBuilder();
            var all = sections.Count == 0 || sections.Any(s => s.Equals("all", StringComparison.OrdinalIgnoreCase));

            if (all || sections.Contains("Experience") && p.Experiences.Any())
            {
                sb.AppendLine("### Work Experience");
                foreach (var e in p.Experiences.OrderByDescending(x => x.StartDate))
                    sb.AppendLine($"- **{e.JobTitle}** at {e.Company} ({e.StartDate:yyyy/MM} - {(e.IsCurrent ? "Present": e.EndDate?.ToString("yyyy/MM"))})\n {e.Description}");

            }
            if (all || sections.Contains("Education") && p.Educations.Any())
            {
                sb.AppendLine("\n### Education");
                foreach (var e in p.Educations)
                    sb.AppendLine($"- {e.Degree} in {e.FieldOfStudy}, {e.Institution} ({e.EndYear})");
            }

            if (all || sections.Contains("Skills") && p.Skills.Any())
            {
                sb.AppendLine("\n### Skills");
                foreach (var g in p.Skills.GroupBy(s => s.Category))
                    sb.AppendLine($"- **{g.Key}**: {string.Join(", ", g.Select(s => s.Name))}");
            }
            if (all || sections.Contains("Certifications") && p.Certifications.Any())
            {
                sb.AppendLine("\n### Certifications");
                foreach (var c in p.Certifications)
                    sb.AppendLine($"- {c.Name} ({c.IssuingOrg}, {c.IssueDate?.ToString("yyyy")})");
            }
            if (all || sections.Contains("Languages") && p.Languages.Any())
            {
                sb.AppendLine("\n### Languages");
                sb.AppendLine(string.Join(", ", p.Languages.Select(l => $"{l.Name} ({l.Proficiency})")));
            }
            if (all || sections.Contains("Interests") && p.Interests.Any())
            {
                sb.AppendLine("\n### Interests");
                sb.AppendLine(string.Join(", ", p.Interests.Select(i => i.Name)));
            }
            if (all || sections.Contains("Position") && p.DesiredPositions.Any())
            {
                sb.AppendLine("\n### Desired Position");
                foreach (var d in p.DesiredPositions)
                    sb.AppendLine($"- {d.Title} ({d.Industry}) - {d.CareerObjective}");
            }

            return sb.ToString();
        }

        private async Task<string?> CallGroqAsync(string model, string system, string user)
        {
            try
            {
                var payload = new
                {
                    model = model,
                    temperature = 0,
                    messages = new[]
                    {
                        new { role = "system", content = system },
                        new { role = "user", content = user }
                    }
                };

                var json = JsonConvert.SerializeObject(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                _http.DefaultRequestHeaders.Clear();
                _http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _groqApiKey);

                _http.Timeout = TimeSpan.FromMinutes(10);

                var response = await _http.PostAsync(
                    "https://api.groq.com/openai/v1/chat/completions",
                    content);

                response.EnsureSuccessStatusCode();

                var body = await response.Content.ReadAsStringAsync();

                dynamic? result = JsonConvert.DeserializeObject<dynamic>(body);

                return result?.choices?[0]?.message?.content?.ToString();
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Groq request failed (model={Model})", model);
                return null;
            }
        }

        private async Task<string?> CallOllamaAsync(string model, string system, string user)
        {
            try
            {
                var payload = new
                {
                    model,
                    stream = false,
                    messages = new[]
                    {
                        new { role = "system", content = system },
                        new { role = "user", content = user}
                    }
                };
                _http.Timeout = TimeSpan.FromHours(1);
                var json = JsonConvert.SerializeObject(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _http.PostAsync($"{_baseUrl}/api/chat", content);

                response.EnsureSuccessStatusCode();

                var body = await response.Content.ReadAsStringAsync();
                dynamic? result = JsonConvert.DeserializeObject<dynamic>(body);
                return result?.message?.content?.ToString();
            }
            catch (System.Exception ex)
            {
                _log.LogError(ex, "Ollama request failed (model={Model})", model);
                return null;
            }
        }
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JobDeconstructor.Models;
using JobDeconstructor.Models.Data;
using Newtonsoft.Json;

namespace JobDeconstructor.Services
{
    public class JobAnalysisService
    {
        private readonly AppDbContext _db;
        private readonly OllamaService _llm;
        private readonly ILogger<JobAnalysisService> _log;

        public JobAnalysisService(AppDbContext db, OllamaService llm, ILogger<JobAnalysisService> log)
        {
            _db = db;
            _llm = llm;
            _log = log;
        }

        public async Task<(List<JobRequirement> Requirements, JobPersona? Persona)> AnalyseJobOfferAsync(Guid jobId, string model = "qwen3:0.6b")
        {
            var job = await _db.JobOffers.FindAsync(jobId) ?? throw new InvalidOperationException("Job not found");

            // - Call LLM -
            _log.LogInformation("Sending job {JobId} to Ollama ({Model})", jobId, model);
            var parsed = await _llm.ParseJobOfferAsync(job.FullOffer, model);

            if (parsed == null)
            {
                _log.LogWarning("LLM returned null for job {JobId}", jobId);
                return (new List<JobRequirement>(), null);
            }

            // - Remove stale data -
            var old = _db.JobRequirements.Where(r => r.JobId == jobId);
            _db.JobRequirements.RemoveRange(old);
            var oldPersona = await _db.JobPersonas.FindAsync(jobId);
            if (oldPersona != null) _db.JobPersonas.Remove(oldPersona);

            // - Map parsed -> EF entities -
            var requirements = new List<JobRequirement>();

            requirements.AddRange(Map(parsed.HardSkills, jobId, "Hard Skill"));
            requirements.AddRange(Map(parsed.SoftSkills, jobId, "Soft Skill"));
            requirements.AddRange(Map(parsed.Tools, jobId, "Tool"));
            requirements.AddRange(Map(parsed.Education, jobId, "Education"));
            requirements.AddRange(Map(parsed.Experience, jobId, "Experience"));
            requirements.AddRange(Map(parsed.Certifications, jobId, "Certification"));

            _db.JobRequirements.AddRange(requirements);

            JobPersona? persona = null;
            if (parsed.Persona != null)
            {
                persona = new JobPersona
                {
                    JobId = jobId,
                    Tone = parsed.Persona.Tone,
                    PrimaryMission = parsed.Persona.PrimaryMission,
                    CompanyValues = JsonConvert.SerializeObject(parsed.Persona.CompanyValues),
                    ImplicitPriotities = JsonConvert.SerializeObject(parsed.Persona.ImplicitPriorities),
                    IdealCandidateSummary = parsed.Persona.IdealCandidateSummary,
                    AnalyzedAt = DateTime.UtcNow
                };
                _db.JobPersonas.Add(persona);
            }

            await _db.SaveChangesAsync();
            _log.LogInformation("Saved {Count} requirements for job {JobId}", requirements.Count, jobId);
            return (requirements, persona);
        }

        private IEnumerable<JobRequirement> Map(List<ParsedRequirment> items, Guid jobId, string category) => 
            items.Select(r => new JobRequirement
            {
                JobId = jobId,
                Category = category,
                EntityName = r.Name,
                ImportanceWeight = Math.Clamp(r.ImportanceWeight, 0f, 1f),
                IsMandatory = r.IsMandatory,
                Context = r.Context
            });
    }
}
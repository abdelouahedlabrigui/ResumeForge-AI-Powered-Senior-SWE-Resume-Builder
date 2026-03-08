using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using JobDeconstructor.Models;
using JobDeconstructor.Models.Data;
using JobDeconstructor.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace JobDeconstructor.Controllers
{
    [Route("[controller]")]
    public class JobAnalysisController : Controller
    {
        private readonly AppDbContext        _db;
        private readonly JobAnalysisService  _analyser;
        private readonly MatchScoringService _scorer;

        public JobAnalysisController(AppDbContext db,
                                     JobAnalysisService analyser,
                                     MatchScoringService scorer)
        {
            _db       = db;
            _analyser = analyser;
            _scorer   = scorer;
        }

        // ── Analyse a job offer (trigger LLM pipeline) ───────────────────
        // [HttpGet("Analysis")]
        [HttpGet("Analyse/{jobId}")]
        public async Task<IActionResult> Analyse(Guid jobId, string model = "qwen3:0.6b")
        {
            var job = await _db.JobOffers.FindAsync(jobId);
            if (job == null) return NotFound();

            ViewBag.AvailableModels = new[] { "qwen3:0.6b", "gemma2:2b", "llama3.2:1b", "mistral:7b" };
            ViewBag.SelectedModel   = model;

            return View(job);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Route("RunAnalysis")]
        public async Task<IActionResult> RunAnalysis(Guid jobId, string model = "qwen3:0.6b")
        {
            await _analyser.AnalyseJobOfferAsync(jobId, model);
            return RedirectToAction(nameof(Result), new { jobId });
        }

        // ── View analysis result ──────────────────────────────────────────
        [Route("Result")]
        public async Task<IActionResult> Result(Guid jobId)
        {
            var job = await _db.JobOffers
                .Include(j => j.Requirements)
                .Include(j => j.Persona)
                .FirstOrDefaultAsync(j => j.Id == jobId);
            if (job == null) return NotFound();

            var vm = new JobAnalysisViewModel
            {
                JobOffer     = job,
                Persona      = job.Persona,
                Requirements = job.Requirements.OrderByDescending(r => r.ImportanceWeight).ToList()
            };
            return View(vm);
        }

        // ── Match a user profile against a job ───────────────────────────
        [Route("Match")]
        public async Task<IActionResult> Match(Guid jobId)
        {
            var job      = await _db.JobOffers.FindAsync(jobId);
            var profiles = await _db.UserProfiles.ToListAsync();
            if (job == null) return NotFound();

            ViewBag.Job      = job;
            ViewBag.Profiles = profiles;
            ViewBag.AvailableModels = new[] { "qwen3:0.6b", "gemma2:2b", "llama3.2:1b" };
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Route("RunMatch")]
        public async Task<IActionResult> RunMatch(Guid jobId, Guid userId, string model = "qwen3:0.6b")
        {
            var result = await _scorer.CalculateAsync(userId, jobId, model);
            return RedirectToAction(nameof(MatchResult), new { resultId = result.Id });
        }

        // ── Display match result ──────────────────────────────────────────
        [Route("MatchResult")]
        public async Task<IActionResult> MatchResult(Guid resultId)
        {
            var result = await _db.MatchResults
                .Include(r => r.JobOffer)
                    .ThenInclude(j => j.Requirements)
                .Include(r => r.JobOffer)
                    .ThenInclude(j => j.Persona)
                .Include(r => r.UserProfile)
                .FirstOrDefaultAsync(r => r.Id == resultId);

            if (result == null) return NotFound();

            var details = result.MatchDetails != null
                ? JsonConvert.DeserializeObject<List<Services.RequirementMatchDetail>>(result.MatchDetails)
                  ?? new()
                : new List<Services.RequirementMatchDetail>();

            ViewBag.Details = details;
            return View(result);
        }
    }
}
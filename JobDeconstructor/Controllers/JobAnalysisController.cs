using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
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
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<JobAnalysisController> _logger;

        public JobAnalysisController(AppDbContext db,
                                     JobAnalysisService analyser,
                                     MatchScoringService scorer,
                                     IHttpClientFactory httpClientFactory,
                                     ILogger<JobAnalysisController> logger)
        {
            _db       = db;
            _analyser = analyser;
            _scorer   = scorer;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        // ── Analyse a job offer (trigger LLM pipeline) ───────────────────
        // [HttpGet("Analysis")]
        [HttpGet("Analyse/{jobId}")]
        public async Task<IActionResult> Analyse(Guid jobId, string model = "gemma4:31b-cloud")
        {
            var job = await _db.JobOffers.FindAsync(jobId);
            if (job == null) return NotFound();

            ViewBag.AvailableModels = new[] { "qwen3:0.6b", "gemma2:2b", "llama3.2:1b", "gemma4:31b-cloud" };
            ViewBag.SelectedModel   = model;

            return View(job);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Route("RunAnalysis")]
        public async Task<IActionResult> RunAnalysis(Guid jobId, string model = "gemma4:31b-cloud")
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

            var matchResults = await _db.MatchResults
                .Where(result => result.JobId == jobId)
                .Include(result => result.UserProfile)
                .OrderByDescending(result => result.CalculatedAt)
                .ToListAsync();

            var vm = new JobAnalysisViewModel
            {
                JobOffer     = job,
                Persona      = job.Persona,
                Requirements = job.Requirements.OrderByDescending(r => r.ImportanceWeight).ToList(),
                MatchResults = matchResults
            };
            return View(vm);
        }

        [Route("MatchResults")]
        public async Task<IActionResult> MatchResults(Guid jobId)
        {
            var job = await _db.JobOffers.FindAsync(jobId);
            if (job == null) return NotFound();

            var matchResults = await _db.MatchResults
                .Where(result => result.JobId == jobId)
                .Include(result => result.UserProfile)
                .OrderByDescending(result => result.CalculatedAt)
                .ToListAsync();

            return View(new JobAnalysisViewModel
            {
                JobOffer = job,
                MatchResults = matchResults
            });
        }

        // ── Match a user profile against a job ───────────────────────────
        [Route("Match")]
        public async Task<IActionResult> Match(Guid jobId, CancellationToken cancellationToken)
        {
            return await BuildMatchViewAsync(jobId, null, null, cancellationToken);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Route("RunMatch")]
        public async Task<IActionResult> RunMatch(
            Guid jobId,
            Guid userId,
            int[]? projectIds,
            string model = "gemma4:31b-cloud",
            CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<ProjectApiProject> selectedProjects = Array.Empty<ProjectApiProject>();
            if (projectIds is { Length: > 0 })
            {
                var (projects, error) = await LoadProjectsAsync(cancellationToken);
                if (error != null)
                {
                    return await BuildMatchViewAsync(jobId, projectIds, error, cancellationToken);
                }

                selectedProjects = projects
                    .Where(project => projectIds.Contains(project.ProjectId))
                    .ToList();
                if (selectedProjects.Count != projectIds.Distinct().Count())
                {
                    return await BuildMatchViewAsync(
                        jobId,
                        projectIds,
                        "One or more selected projects are no longer available. Review your selection and try again.",
                        cancellationToken);
                }
            }

            var result = await _scorer.CalculateAsync(userId, jobId, model, selectedProjects);
            return RedirectToAction(nameof(MatchResult), new { resultId = result.Id });
        }

        private async Task<IActionResult> BuildMatchViewAsync(
            Guid jobId,
            int[]? selectedProjectIds,
            string? projectError,
            CancellationToken cancellationToken)
        {
            var job = await _db.JobOffers.FindAsync(new object[] { jobId }, cancellationToken);
            if (job == null) return NotFound();

            var (projects, loadError) = await LoadProjectsAsync(cancellationToken);
            ViewBag.Job = job;
            ViewBag.Profiles = await _db.UserProfiles.ToListAsync(cancellationToken);
            ViewBag.Projects = projects;
            ViewBag.SelectedProjectIds = selectedProjectIds ?? Array.Empty<int>();
            ViewBag.ProjectError = projectError ?? loadError;
            ViewBag.AvailableModels = new[] { "qwen3:0.6b", "gemma2:2b", "llama3.2:1b", "gemma4:31b-cloud" };
            return View("Match");
        }

        private async Task<(List<ProjectApiProject> Projects, string? Error)> LoadProjectsAsync(
            CancellationToken cancellationToken)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("ProjectsApi");
                using var response = await client.GetAsync("api/projects", cancellationToken);
                response.EnsureSuccessStatusCode();
                var projects = await response.Content.ReadFromJsonAsync<List<ProjectApiProject>>(
                    cancellationToken: cancellationToken);
                return (projects ?? new List<ProjectApiProject>(), null);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return (new List<ProjectApiProject>(), "The projects service timed out.");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Unable to load projects for job matching.");
                return (new List<ProjectApiProject>(), "Projects could not be loaded. You can still match using the profile alone.");
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                _logger.LogError(ex, "The projects service returned invalid data for job matching.");
                return (new List<ProjectApiProject>(), "The projects service returned invalid data.");
            }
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
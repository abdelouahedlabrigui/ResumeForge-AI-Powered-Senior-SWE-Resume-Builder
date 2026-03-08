using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using JobDeconstructor.Models.Data;
using JobDeconstructor.Models.V2Models;
using JobDeconstructor.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JobDeconstructor.Controllers
{
    [Route("[controller]")]
    public class ResumeController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IGroqService _groq;
        private readonly IV2OllamaService _ollama;
        private readonly IPdfService _pdf;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ResumeController> _logger;

        public ResumeController(
            AppDbContext db,
            IGroqService groq,
            IV2OllamaService ollama,
            IPdfService pdf,
            IWebHostEnvironment env,
            ILogger<ResumeController> logger)
        {
            _db     = db;
            _groq   = groq;
            _ollama = ollama;
            _pdf    = pdf;
            _env    = env;
            _logger = logger;
        }

        // ── List all resumes ──────────────────────────────────────────────
        [HttpGet("Index")]
        public async Task<IActionResult> Index()
        {
            var resumes = await _db.Resumes
                .Include(r => r.V2AssessmentFeedbacks)
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync();
            return View(resumes);
        }

        // ── Create / Edit form ───────────────────────────────────────────
        [HttpGet("Create")]
        public async Task<IActionResult> Create(int? id)
        {
            ResumeFormViewModel vm;

            if (id.HasValue)
            {
                var resume = await LoadFullResume(id.Value);
                if (resume == null) return NotFound();

                vm = new ResumeFormViewModel
                {
                    Resume          = resume,
                    WorkExperiences = resume.V2WorkExperiences.OrderBy(x => x.DisplayOrder).ToList(),
                    Educations      = resume.V2Educations.OrderBy(e => e.DisplayOrder).ToList(),
                    Skills          = resume.V2Skills.ToList(),
                    Certifications  = resume.V2Certifications.ToList(),
                    References      = resume.V2References.ToList()
                };
            }
            else
            {
                vm = new ResumeFormViewModel
                {
                    WorkExperiences = new List<V2WorkExperience> { new() },
                    Educations      = new List<V2Education> { new() },
                    Skills          = new List<V2Skill> { new() },
                    Certifications  = new List<V2Certification>(),
                    References      = new List<V2Reference>()
                };
            }

            return View("~/Views/Resume/Create.cshtml", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ResumeFormViewModel vm)
        {
            // Handle image upload
            if (vm.ProfileImage != null && vm.ProfileImage.Length > 0)
            {
                var ext      = Path.GetExtension(vm.ProfileImage.FileName).ToLowerInvariant();
                var allowed  = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                if (allowed.Contains(ext))
                {
                    var uploads = Path.Combine(_env.WebRootPath, "uploads");
                    Directory.CreateDirectory(uploads);
                    var fileName = $"{Guid.NewGuid()}{ext}";
                    var filePath = Path.Combine(uploads, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await vm.ProfileImage.CopyToAsync(stream);
                    vm.Resume.ProfileImagePath = fileName;
                }
            }

            vm.Resume.UpdatedAt = DateTime.UtcNow;

            if (vm.Resume.Id == 0)
            {
                _db.Resumes.Add(vm.Resume);
                await _db.SaveChangesAsync();
            }
            else
            {
                _db.Resumes.Update(vm.Resume);
                // Remove and re-add child collections
                var oldExp  = _db.V2WorkExperiences.Where(x => x.ResumeId == vm.Resume.Id);
                var oldEdu  = _db.V2Educations.Where(x => x.ResumeId == vm.Resume.Id);
                var oldSkl  = _db.V2Skills.Where(x => x.ResumeId == vm.Resume.Id);
                var oldCrt  = _db.V2Certifications.Where(x => x.ResumeId == vm.Resume.Id);
                var oldRef  = _db.V2References.Where(x => x.ResumeId == vm.Resume.Id);
                _db.V2WorkExperiences.RemoveRange(oldExp);
                _db.V2Educations.RemoveRange(oldEdu);
                _db.V2Skills.RemoveRange(oldSkl);
                _db.V2Certifications.RemoveRange(oldCrt);
                _db.V2References.RemoveRange(oldRef);
                await _db.SaveChangesAsync();
            }

            // Attach child items
            int order = 0;
            foreach (var item in (vm.WorkExperiences ?? new()).Where(x => !string.IsNullOrEmpty(x.CompanyName)))
            {
                item.ResumeId = vm.Resume.Id;
                item.DisplayOrder = order++;
                _db.V2WorkExperiences.Add(item);
            }
            order = 0;
            foreach (var item in (vm.Educations ?? new()).Where(x => !string.IsNullOrEmpty(x.InstitutionName)))
            {
                item.ResumeId = vm.Resume.Id;
                item.DisplayOrder = order++;
                _db.V2Educations.Add(item);
            }
            foreach (var item in (vm.Skills ?? new()).Where(x => !string.IsNullOrEmpty(x.Name)))
            {
                item.ResumeId = vm.Resume.Id;
                _db.V2Skills.Add(item);
            }
            foreach (var item in (vm.Certifications ?? new()).Where(x => !string.IsNullOrEmpty(x.Name)))
            {
                item.ResumeId = vm.Resume.Id;
                _db.V2Certifications.Add(item);
            }
            foreach (var item in (vm.References ?? new()).Where(x => !string.IsNullOrEmpty(x.Name)))
            {
                item.ResumeId = vm.Resume.Id;
                _db.V2References.Add(item);
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "Resume saved successfully!";
            return RedirectToAction("Assessment", new { id = vm.Resume.Id });
        }

        // ── Assessment Dashboard ─────────────────────────────────────────
        [HttpGet("Assessment")]
        public async Task<IActionResult> Assessment(int id)
        {
            var resume = await LoadFullResume(id);
            if (resume == null) return NotFound();

            var vm = new AssessmentViewModel
            {
                Resume          = resume,
                FeedbackHistory = resume.V2AssessmentFeedbacks.OrderBy(a => a.Iteration).ToList(),
                LatestFeedback  = resume.V2AssessmentFeedbacks.OrderByDescending(a => a.Iteration).FirstOrDefault(),
                ScoreHistory    = resume.V2AssessmentFeedbacks
                    .OrderBy(a => a.Iteration)
                    .Select(a => new ScoreHistoryPoint
                    {
                        Iteration = a.Iteration,
                        Score     = a.OverallScore,
                        Date      = a.CreatedAt
                    }).ToList()
            };

            return View("~/Views/Resume/Assessment.cshtml", vm);
        }

        // ── Run Groq Assessment ──────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> RunGroqAssessment(int id)
        {
            var resume = await LoadFullResume(id);
            if (resume == null) return NotFound();

            try
            {
                var result    = await _groq.AssessResumeAsync(resume);
                var iteration = (resume.V2AssessmentFeedbacks.Max(a => (int?)a.Iteration) ?? 0) + 1;

                var feedback = MapToFeedback(result, id, "Groq", iteration);
                _db.AssessmentFeedbacks.Add(feedback);

                resume.OverallScore = result.OverallScore * 10; // Scale to 0-100
                resume.UpdatedAt    = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                TempData["Success"] = $"Groq assessment complete — Score: {result.OverallScore}/10";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Groq assessment failed");
                TempData["Error"] = $"Groq assessment failed: {ex.Message}";
            }

            return RedirectToAction("Assessment", new { id });
        }

        // ── Run Ollama Iterative Critique ────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> RunOllamaCritique(int id)
        {
            var resume = await LoadFullResume(id);
            if (resume == null) return NotFound();

            try
            {
                var iteration = (resume.V2AssessmentFeedbacks.Max(a => (int?)a.Iteration) ?? 0) + 1;
                var result    = await _ollama.CritiqueResumeAsync(resume, iteration);

                var feedback = MapToFeedback(result, id, "Ollama", iteration);
                _db.AssessmentFeedbacks.Add(feedback);

                resume.OverallScore = result.OverallScore * 10;
                resume.UpdatedAt    = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                TempData["Success"] = $"Ollama critique #{iteration} complete — Score: {result.OverallScore}/10";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ollama critique failed");
                TempData["Error"] = $"Ollama critique failed: {ex.Message}";
            }

            return RedirectToAction("Assessment", new { id });
        }

        // ── Get Improvement for a specific section ───────────────────────
        [HttpPost]
        public async Task<IActionResult> GetSectionImprovement(int id, string section, string content)
        {
            var resume = await LoadFullResume(id);
            if (resume == null) return NotFound();

            var previousFeedback = resume.V2AssessmentFeedbacks
                .OrderByDescending(a => a.Iteration)
                .Select(a => section switch
                {
                    "summary"    => a.SummaryFeedback,
                    "experience" => a.ExperienceFeedback,
                    "education"  => a.EducationFeedback,
                    "skills"     => a.SkillsFeedback,
                    _            => a.GeneralRecommendations
                })
                .FirstOrDefault() ?? "";

            var suggestions = await _ollama.GetImprovementSuggestionsAsync(section, content, previousFeedback);
            return Json(new { suggestions });
        }

        // ── Download PDF ─────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> DownloadPdf(int id)
        {
            var resume = await LoadFullResume(id);
            if (resume == null) return NotFound();

            var pdfBytes = await _pdf.GenerateResumeAsync(resume);
            var fileName = $"{resume.FullName.Replace(" ", "_")}_Resume_{DateTime.Now:yyyyMMdd}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }

        // ── Preview PDF ──────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> PreviewPdf(int id)
        {
            var resume = await LoadFullResume(id);
            if (resume == null) return NotFound();

            var pdfBytes = await _pdf.GenerateResumeAsync(resume);
            return File(pdfBytes, "application/pdf");
        }

        // ── Delete ───────────────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var resume = await _db.Resumes.FindAsync(id);
            if (resume != null)
            {
                _db.Resumes.Remove(resume);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }

        // ── Helpers ──────────────────────────────────────────────────────
        private async Task<V2Resume?> LoadFullResume(int id) =>
            await _db.Resumes
                .Include(r => r.V2WorkExperiences)
                .Include(r => r.V2Educations)
                .Include(r => r.V2Skills)
                .Include(r => r.V2Certifications)
                .Include(r => r.V2References)
                .Include(r => r.V2AssessmentFeedbacks)
                .FirstOrDefaultAsync(r => r.Id == id);

        private static AssessmentFeedback MapToFeedback(
            LlmAssessmentResult r, int resumeId, string provider, int iteration) => new()
        {
            ResumeId               = resumeId,
            Provider               = provider,
            SummaryScore           = r.SummaryScore,
            ExperienceScore        = r.ExperienceScore,
            EducationScore         = r.EducationScore,
            SkillsScore            = r.SkillsScore,
            OverallScore           = r.OverallScore,
            SummaryFeedback        = r.SummaryFeedback,
            ExperienceFeedback     = r.ExperienceFeedback,
            EducationFeedback      = r.EducationFeedback,
            SkillsFeedback         = r.SkillsFeedback,
            GeneralRecommendations = r.GeneralRecommendations,
            AtsFeedback            = r.AtsFeedback,
            MissingKeywords        = r.MissingKeywords,
            Iteration              = iteration,
            CreatedAt              = DateTime.UtcNow
        };
    }
}
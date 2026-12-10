using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using JobDeconstructor.Models;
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
            var profileSources = await _db.UserProfiles
                .OrderBy(profile => profile.LastName)
                .ThenBy(profile => profile.FirstName)
                .ToListAsync();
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
                    References      = resume.V2References.ToList(),
                    Projects        = resume.V2Projects.OrderBy(project => project.DisplayOrder).ToList(),
                    Languages       = resume.V2Languages.ToList(),
                    Interests       = resume.V2Interests.ToList(),
                    DesiredPositions = resume.V2DesiredPositions.ToList(),
                    ProfileSources = profileSources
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
                    References      = new List<V2Reference>(),
                    Projects        = new List<V2Project>(),
                    Languages       = new List<V2Language>(),
                    Interests       = new List<V2Interest>(),
                    DesiredPositions = new List<V2DesiredPosition>(),
                    ProfileSources  = profileSources
                };
            }

            return View("~/Views/Resume/Create.cshtml", vm);
        }

        [HttpGet("ProfileData")]
        public async Task<IActionResult> ProfileData(Guid id, CancellationToken cancellationToken)
        {
            var profile = await _db.UserProfiles
                .AsSplitQuery()
                .Include(item => item.Experiences)
                .Include(item => item.Educations)
                .Include(item => item.Skills)
                .Include(item => item.Certifications)
                .Include(item => item.Languages)
                .Include(item => item.Interests)
                .Include(item => item.DesiredPositions)
                .Include(item => item.Projects)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

            if (profile == null) return NotFound();

            return Json(new
            {
                id = profile.Id,
                firstName = profile.FirstName,
                lastName = profile.LastName,
                email = profile.Email,
                phone = profile.Phone,
                location = profile.Location,
                linkedInUrl = profile.LinkedInUrl,
                portfolioUrl = profile.PortfolioUrl,
                experiences = profile.Experiences.Select(item => new
                {
                    item.JobTitle,
                    companyName = item.Company,
                    item.Location,
                    item.EmploymentType,
                    item.StartDate,
                    item.EndDate,
                    item.IsCurrent,
                    responsibilities = item.Description
                }),
                educations = profile.Educations.Select(item => new
                {
                    item.Degree,
                    institutionName = item.Institution,
                    major = item.FieldOfStudy,
                    item.StartYear,
                    graduationYear = item.EndYear,
                    item.GPA,
                    item.Description
                }),
                skills = profile.Skills.Select(item => new
                {
                    item.Name,
                    item.Category,
                    item.Proficiency,
                    item.YearsOfExperience
                }),
                certifications = profile.Certifications.Select(item => new
                {
                    item.Name,
                    issuingOrganization = item.IssuingOrg,
                    dateObtained = item.IssueDate,
                    expirationDate = item.ExpirationDate,
                    licenseNumber = item.LicenseNumber,
                    item.CredentialUrl
                }),
                projects = profile.Projects.Select(item => new
                {
                    item.ProjectName,
                    item.Description,
                    item.RepositoryUrl,
                    item.SourceFileName,
                    item.MarkdownContent
                }),
                languages = profile.Languages.Select(item => new { item.Name, item.Proficiency }),
                interests = profile.Interests.Select(item => new { item.Name, item.Description }),
                desiredPositions = profile.DesiredPositions.Select(item => new
                {
                    title = item.Title,
                    item.Industry,
                    item.EmploymentType,
                    item.ExpectedSalary,
                    item.CareerObjective
                })
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HttpPost("Create")]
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
                var oldProjects = _db.V2Projects.Where(x => x.ResumeId == vm.Resume.Id);
                var oldLanguages = _db.V2Languages.Where(x => x.ResumeId == vm.Resume.Id);
                var oldInterests = _db.V2Interests.Where(x => x.ResumeId == vm.Resume.Id);
                var oldDesiredPositions = _db.V2DesiredPositions.Where(x => x.ResumeId == vm.Resume.Id);
                _db.V2WorkExperiences.RemoveRange(oldExp);
                _db.V2Educations.RemoveRange(oldEdu);
                _db.V2Skills.RemoveRange(oldSkl);
                _db.V2Certifications.RemoveRange(oldCrt);
                _db.V2References.RemoveRange(oldRef);
                _db.V2Projects.RemoveRange(oldProjects);
                _db.V2Languages.RemoveRange(oldLanguages);
                _db.V2Interests.RemoveRange(oldInterests);
                _db.V2DesiredPositions.RemoveRange(oldDesiredPositions);
                await _db.SaveChangesAsync();
            }

            // Attach child items
            int order = 0;
            foreach (var item in (vm.WorkExperiences ?? new()).Where(x => !string.IsNullOrEmpty(x.CompanyName)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                item.DisplayOrder = order++;
                _db.V2WorkExperiences.Add(item);
            }
            order = 0;
            foreach (var item in (vm.Educations ?? new()).Where(x => !string.IsNullOrEmpty(x.InstitutionName)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                item.DisplayOrder = order++;
                _db.V2Educations.Add(item);
            }
            foreach (var item in (vm.Skills ?? new()).Where(x => !string.IsNullOrEmpty(x.Name)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                _db.V2Skills.Add(item);
            }
            foreach (var item in (vm.Certifications ?? new()).Where(x => !string.IsNullOrEmpty(x.Name)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                _db.V2Certifications.Add(item);
            }
            foreach (var item in (vm.References ?? new()).Where(x => !string.IsNullOrEmpty(x.Name)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                _db.V2References.Add(item);
            }
            order = 0;
            foreach (var item in (vm.Projects ?? new()).Where(item => !string.IsNullOrWhiteSpace(item.ProjectName)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                item.DisplayOrder = order++;
                _db.V2Projects.Add(item);
            }
            foreach (var item in (vm.Languages ?? new()).Where(item => !string.IsNullOrWhiteSpace(item.Name)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                _db.V2Languages.Add(item);
            }
            foreach (var item in (vm.Interests ?? new()).Where(item => !string.IsNullOrWhiteSpace(item.Name)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                _db.V2Interests.Add(item);
            }
            foreach (var item in (vm.DesiredPositions ?? new()).Where(item => !string.IsNullOrWhiteSpace(item.Title)))
            {
                item.Id = 0;
                item.ResumeId = vm.Resume.Id;
                _db.V2DesiredPositions.Add(item);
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
        [HttpGet("DownloadPdf")]
        public async Task<IActionResult> DownloadPdf(int id)
        {
            var resume = await LoadFullResume(id);
            if (resume == null) return NotFound();

            var pdfBytes = await _pdf.GenerateResumeAsync(resume);
            var fileName = $"{resume.FullName.Replace(" ", "_")}_Resume_{DateTime.Now:yyyyMMdd}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }

        // ── Preview PDF ──────────────────────────────────────────────────
        [HttpGet("PreviewPdf")]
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
                .Include(r => r.V2Projects)
                .Include(r => r.V2Languages)
                .Include(r => r.V2Interests)
                .Include(r => r.V2DesiredPositions)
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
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
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JobDeconstructor.Controllers
{
    [Route("[controller]")]
    public class UserProfileController : Controller
    {
        private readonly AppDbContext _db;
        private readonly OllamaService _llm;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<UserProfileController> _logger;

        public UserProfileController(
            AppDbContext db,
            OllamaService llm,
            IHttpClientFactory httpClientFactory,
            ILogger<UserProfileController> logger)
        {
            _db = db;
            _llm = llm;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        // - INDEX
        [Route("Index")]
        public async Task<IActionResult> Index()
        {
            var profiles = await _db.UserProfiles.ToListAsync();
            return View(profiles);
        }

        // - DASHBOARD (full profile view)
        [Route("Dashboard")]
        public async Task<IActionResult> Dashboard(Guid id)
        {
            var profile = await LoadFullProfile(id);
            if (profile == null) return NotFound();
            return View(profile);
        }

        [HttpGet("Projects")]
        public async Task<IActionResult> Projects(Guid? userProfileId, CancellationToken cancellationToken)
        {
            var viewModel = new ProjectDashboardViewModel
            {
                UserProfileId = userProfileId,
                StatusMessage = TempData["ProjectStatus"] as string
            };

            if (userProfileId.HasValue)
            {
                viewModel.Profile = await _db.UserProfiles
                    .Include(profile => profile.Projects)
                    .FirstOrDefaultAsync(profile => profile.Id == userProfileId.Value, cancellationToken);
                if (viewModel.Profile == null) return NotFound();
                viewModel.AssignedProjectIds = viewModel.Profile.Projects
                    .Select(project => project.ProjectId)
                    .ToHashSet();
            }
            else
            {
                viewModel.Profiles = await _db.UserProfiles
                    .OrderBy(profile => profile.LastName)
                    .ThenBy(profile => profile.FirstName)
                    .ToListAsync(cancellationToken);
            }

            try
            {
                var client = _httpClientFactory.CreateClient("ProjectsApi");
                using var response = await client.GetAsync("api/projects", cancellationToken);
                response.EnsureSuccessStatusCode();

                viewModel.Projects = await response.Content
                    .ReadFromJsonAsync<List<ProjectApiProject>>(cancellationToken: cancellationToken)
                    ?? new List<ProjectApiProject>();
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                viewModel.ProjectServiceAvailable = false;
                viewModel.ErrorMessage = "The projects service timed out. Please try again.";
            }
            catch (HttpRequestException ex)
            {
                viewModel.ProjectServiceAvailable = false;
                _logger.LogError(ex, "Unable to load projects from the projects service.");
                viewModel.ErrorMessage = "Could not load projects. Check that the projects service is running.";
            }
            catch (JsonException ex)
            {
                viewModel.ProjectServiceAvailable = false;
                _logger.LogError(ex, "The projects service returned an invalid response.");
                viewModel.ErrorMessage = "The projects service returned data that could not be displayed.";
            }

            if (!viewModel.ProjectServiceAvailable && viewModel.Profile != null)
            {
                viewModel.Projects = viewModel.Profile.Projects.Select(project => new ProjectApiProject
                {
                    ProjectId = project.ProjectId,
                    ProjectName = project.ProjectName,
                    Description = project.Description,
                    RepositoryUrl = project.RepositoryUrl,
                    SourceFileName = project.SourceFileName,
                    RawContent = project.MarkdownContent,
                    CreatedAt = project.CreatedAt
                }).ToList();
            }

            return View(viewModel);
        }

        [HttpPost("AssignProject"), ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignProject(Guid userProfileId, int projectId, CancellationToken cancellationToken)
        {
            var profile = await _db.UserProfiles
                .Include(userProfile => userProfile.Projects)
                .FirstOrDefaultAsync(userProfile => userProfile.Id == userProfileId, cancellationToken);
            if (profile == null) return NotFound();

            try
            {
                var client = _httpClientFactory.CreateClient("ProjectsApi");
                using var response = await client.GetAsync("api/projects", cancellationToken);
                response.EnsureSuccessStatusCode();
                var projects = await response.Content.ReadFromJsonAsync<List<ProjectApiProject>>(
                    cancellationToken: cancellationToken) ?? new List<ProjectApiProject>();
                var sourceProject = projects.FirstOrDefault(project => project.ProjectId == projectId);

                if (sourceProject == null)
                {
                    TempData["ProjectStatus"] = "That project is no longer available.";
                    return RedirectToAction(nameof(Projects), new { userProfileId });
                }

                var project = await _db.Projects.FindAsync(new object[] { projectId }, cancellationToken);
                if (project == null)
                {
                    project = new Project { ProjectId = projectId };
                    _db.Projects.Add(project);
                }

                project.ProjectName = sourceProject.ProjectName;
                project.Description = sourceProject.Description;
                project.RepositoryUrl = sourceProject.RepositoryUrl;
                project.SourceFileName = sourceProject.SourceFileName ?? sourceProject.MarkdownFile?.Filename;
                project.MarkdownContent = sourceProject.MarkdownContent;
                project.CreatedAt = sourceProject.CreatedAt;

                if (profile.Projects.All(assigned => assigned.ProjectId != projectId))
                    profile.Projects.Add(project);

                await _db.SaveChangesAsync(cancellationToken);
                TempData["ProjectStatus"] = "Project assigned to the profile.";
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                TempData["ProjectStatus"] = "The projects service timed out. The project was not assigned.";
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Unable to load projects while assigning project {ProjectId}.", projectId);
                TempData["ProjectStatus"] = "Could not verify the project with the projects service.";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "The projects service returned invalid data while assigning project {ProjectId}.", projectId);
                TempData["ProjectStatus"] = "The projects service returned data that could not be displayed.";
            }

            return RedirectToAction(nameof(Projects), new { userProfileId });
        }

        [HttpPost("RemoveProject"), ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveProject(Guid userProfileId, int projectId, CancellationToken cancellationToken)
        {
            var profile = await _db.UserProfiles
                .Include(userProfile => userProfile.Projects)
                .FirstOrDefaultAsync(userProfile => userProfile.Id == userProfileId, cancellationToken);
            if (profile == null) return NotFound();

            var project = profile.Projects.FirstOrDefault(assigned => assigned.ProjectId == projectId);
            if (project != null)
            {
                profile.Projects.Remove(project);
                await _db.SaveChangesAsync(cancellationToken);
            }

            TempData["ProjectStatus"] = "Project removed from the profile.";
            return RedirectToAction(nameof(Projects), new { userProfileId });
        }

        // - Create
        [Route("Create")]
        public IActionResult Create() => View(new UserProfile());

        [HttpPost, ValidateAntiForgeryToken]
        [Route("Create")]
        public async Task<IActionResult> Create(UserProfile model)
        {
            if (!ModelState.IsValid) return View(model);
            model.Id = Guid.NewGuid();
            model.CreatedAt = DateTime.UtcNow;
            model.UpdatedAt = DateTime.UtcNow;
            _db.UserProfiles.Add(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Dashboard), new {id = model.Id});
        }

        // - EDIT BASIC INFO
        [Route("Edit")]
        public async Task<IActionResult> Edit(Guid id)
        {
            var p = await _db.UserProfiles.FindAsync(id);
            if (p == null) return NotFound();
            return View(p);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Route("Edit")]
        public async Task<IActionResult> Edit(Guid id, UserProfile model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            model.UpdatedAt = DateTime.UtcNow;
            _db.Update(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Dashboard), new {id});
        }

        [HttpGet("WorkExperience")]
        public async Task<IActionResult> WorkExperience(CancellationToken cancellationToken)
        {
            var profiles = await _db.UserProfiles
                .OrderByDescending(profile => profile.Id)
                .ToListAsync(cancellationToken);
            var viewModel = new WorkExperienceViewModel
            {
                Profiles = profiles,
                SelectedProfileId = profiles.FirstOrDefault()?.Id ?? Guid.Empty
            };

            return View(viewModel);
        }

        [HttpGet("AssignedProjects")]
        public async Task<IActionResult> AssignedProjects(Guid userProfileId, CancellationToken cancellationToken)
        {
            var profile = await _db.UserProfiles
                .Include(userProfile => userProfile.Projects)
                .FirstOrDefaultAsync(userProfile => userProfile.Id == userProfileId, cancellationToken);
            if (profile == null) return NotFound();

            var assignedProjectIds = profile.Projects.Select(project => project.ProjectId).ToHashSet();
            if (assignedProjectIds.Count == 0) return Json(Array.Empty<object>());

            try
            {
                var client = _httpClientFactory.CreateClient("ProjectsApi");
                using var response = await client.GetAsync("api/projects", cancellationToken);
                response.EnsureSuccessStatusCode();
                var projects = await response.Content.ReadFromJsonAsync<List<ProjectApiProject>>(
                    cancellationToken: cancellationToken) ?? new List<ProjectApiProject>();

                return Json(projects
                    .Where(project => assignedProjectIds.Contains(project.ProjectId))
                    .Select(project => new
                    {
                        projectId = project.ProjectId,
                        projectName = project.ProjectName,
                        description = project.Description,
                        experiences = project.Experiences.Select((experience, index) => new
                        {
                            index,
                            description = experience.DescriptionText,
                            impactScore = experience.ImpactScore
                        }),
                        outcomes = project.Outcomes.Select((outcome, index) => new
                        {
                            index,
                            content = outcome.Content
                        }),
                        skills = project.Skills.Select(skill => skill.SkillName)
                    }));
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "The projects service timed out." });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Unable to load assigned projects for profile {UserProfileId}.", userProfileId);
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Could not load projects. Check that the projects service is running." });
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "The projects service returned invalid assigned project data.");
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "The projects service returned data that could not be displayed." });
            }
        }

        [HttpGet("OllamaModels")]
        public async Task<IActionResult> OllamaModels(CancellationToken cancellationToken)
        {
            try
            {
                return Json(new { models = await _llm.GetAvailableModelsAsync(cancellationToken) });
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Ollama timed out while loading available models." });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Unable to load available Ollama models.");
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Could not load Ollama models. Check that Ollama is running." });
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Ollama returned invalid model data.");
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "Ollama returned model data that could not be displayed." });
            }
        }

        [HttpPost("GenerateExperienceDraft"), ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateExperienceDraft(
            [FromBody] WorkExperienceDraftRequest request,
            CancellationToken cancellationToken)
        {
            if (request.UserProfileId == Guid.Empty || request.ProjectId <= 0
                || string.IsNullOrWhiteSpace(request.Model) || request.Model.Length > 200)
            {
                return BadRequest(new { message = "Choose a profile, project, and Ollama model." });
            }

            var isAssigned = await _db.UserProfiles
                .Where(profile => profile.Id == request.UserProfileId)
                .SelectMany(profile => profile.Projects)
                .AnyAsync(project => project.ProjectId == request.ProjectId, cancellationToken);
            if (!isAssigned) return BadRequest(new { message = "That project is not assigned to the selected profile." });

            try
            {
                var client = _httpClientFactory.CreateClient("ProjectsApi");
                using var response = await client.GetAsync("api/projects", cancellationToken);
                response.EnsureSuccessStatusCode();
                var projects = await response.Content.ReadFromJsonAsync<List<ProjectApiProject>>(
                    cancellationToken: cancellationToken) ?? new List<ProjectApiProject>();
                var project = projects.FirstOrDefault(item => item.ProjectId == request.ProjectId);
                if (project == null)
                    return BadRequest(new { message = "The selected project is no longer available." });

                if (request.ExperienceIndices.Any(index => index < 0 || index >= project.Experiences.Count)
                    || request.OutcomeIndices.Any(index => index < 0 || index >= project.Outcomes.Count))
                {
                    return BadRequest(new { message = "One or more selected project details are invalid." });
                }

                var selectedDetails = request.ExperienceIndices.Distinct()
                    .Select(index => project.Experiences[index])
                    .Where(experience => !string.IsNullOrWhiteSpace(experience.DescriptionText))
                    .Select(experience => experience.ImpactScore.HasValue
                        ? $"{experience.DescriptionText} (impact score: {experience.ImpactScore.Value})"
                        : experience.DescriptionText!)
                    .Concat(request.OutcomeIndices.Distinct()
                        .Select(index => project.Outcomes[index].Content)
                        .Where(content => !string.IsNullOrWhiteSpace(content))
                        .Select(content => content!))
                    .ToList();

                if (selectedDetails.Count == 0)
                    return BadRequest(new { message = "Select at least one project experience or outcome." });

                await foreach (var chunk in _llm.GenerateWorkExperienceStreamAsync(
                    request.Model.Trim(),
                    project.ProjectName,
                    project.Description,
                    selectedDetails,
                    cancellationToken))
                {
                    await WriteExperienceDraftEventAsync(new { type = "chunk", content = chunk }, cancellationToken);
                }

                await WriteExperienceDraftEventAsync(new { type = "complete" }, cancellationToken);
                return new EmptyResult();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Ollama timed out while generating a work experience draft.");
                if (!Response.HasStarted)
                    return StatusCode(StatusCodes.Status504GatewayTimeout,
                        new { message = "Ollama timed out while generating the draft." });

                await WriteExperienceDraftEventAsync(
                    new { type = "error", message = "Ollama timed out before finishing the draft." },
                    cancellationToken);
                return new EmptyResult();
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException)
            {
                _logger.LogError(ex, "Failed to generate a work experience draft.");
                if (!Response.HasStarted)
                    return StatusCode(StatusCodes.Status502BadGateway,
                        new { message = "Ollama could not generate the draft. Check that it is running and the selected model is available." });

                await WriteExperienceDraftEventAsync(
                    new { type = "error", message = "Draft generation stopped because Ollama returned an error." },
                    cancellationToken);
                return new EmptyResult();
            }
        }

        private async Task WriteExperienceDraftEventAsync(object draftEvent, CancellationToken cancellationToken)
        {
            if (!Response.HasStarted)
            {
                Response.ContentType = "application/x-ndjson";
                Response.Headers["Cache-Control"] = "no-cache";
            }

            await Response.WriteAsync(JsonSerializer.Serialize(draftEvent) + "\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }

        [HttpGet("WorkExperienceIndex")]
        public async Task<IActionResult> WorkExperienceIndex(Guid userProfileId)
        {

            var profile = await _db.UserProfiles.Where(w => w.Id == userProfileId).ToListAsync();
            var experiences = await _db.WorkExperiences.Where(W => W.UserProfileId == userProfileId).ToListAsync();
            NewExperienceViewModel viewModel = new NewExperienceViewModel
            {
                Profile = profile[0],
                WorkExperiences = experiences
            };
            return View(viewModel);
        }

        // EXPERIENCE

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("AddExperience")]
        public async Task<IActionResult> AddExperience(WorkExperienceViewModel vm)
        {
            vm.Profiles = await _db.UserProfiles
                .OrderByDescending(profile => profile.Id)
                .ToListAsync();
            if (!vm.Profiles.Any(profile => profile.Id == vm.SelectedProfileId))
            {
                ModelState.AddModelError(nameof(vm.SelectedProfileId), "Select a valid profile.");
            }
            if (!ModelState.IsValid) return View("WorkExperience", vm);

            vm.NewExperience.UserProfileId = vm.SelectedProfileId;
            _db.WorkExperiences.Add(vm.NewExperience);
            await _db.SaveChangesAsync();
            return RedirectToAction("WorkExperienceIndex", new { userProfileId = vm.SelectedProfileId});
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("DeleteExperience")]
        public async Task<IActionResult> DeleteExperience(Guid id, Guid profileId)
        {
            var e = await _db.WorkExperiences.FindAsync(id);
            if (e != null)  { _db.WorkExperiences.Remove(e); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard), new {id = profileId});
        }

        [HttpGet("Education")]
        public async Task<IActionResult> Education()
        {
            var viewModel = new EducationViewModel
            {
                Profiles = await _db.UserProfiles.OrderByDescending(o => o.Id).ToListAsync()
            };
            
            return View(viewModel);
        }

        [HttpGet("EducationIndex")]
        public async Task<IActionResult> EducationIndex(Guid userProfileId)
        {
            var profile = await _db.UserProfiles.Where(w => w.Id == userProfileId).ToListAsync();
            var educations = await _db.Educations.Where(W => W.UserProfileId == userProfileId).ToListAsync();
            NewEducationViewModel viewModel = new NewEducationViewModel
            {
                Profile = profile[0],
                Educations = educations
            };
            return View(viewModel);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("AddEducation")]
        public async Task<IActionResult> AddEducation(EducationViewModel vm)
        {
            vm.NewEducations.UserProfileId = vm.SelectedProfileId;
            _db.Educations.Add(vm.NewEducations);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(EducationIndex), new { userProfileId = vm.SelectedProfileId});
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("DeleteEducation")]
        public async Task<IActionResult> DeleteEducation(Guid id, Guid profileId)
        {
            var e = await _db.Educations.FindAsync(id);
            if (e != null) { _db.Educations.Remove(e); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard), new {id = profileId});
        }

        [HttpGet("Skill")]
        public async Task<IActionResult> Skill()
        {
            var viewModel = new SkillViewModel
            {
                Profiles = await _db.UserProfiles.OrderByDescending(o => o.Id).ToListAsync()
            };
            
            return View(viewModel);
        }

        [HttpGet("SkillIndex")]
        public async Task<IActionResult> SkillIndex(Guid userProfileId)
        {
            var profile = await _db.UserProfiles.Where(w => w.Id == userProfileId).ToListAsync();
            var skills = await _db.Skills.Where(W => W.UserProfileId == userProfileId).ToListAsync();
            NewSkillViewModel viewModel = new NewSkillViewModel
            {
                Profile = profile[0],
                Skills = skills
            };
            return View(viewModel);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("AddSkill")]
        public async Task<IActionResult> AddSkill(SkillViewModel vm)
        {
            vm.NewSkills.UserProfileId = vm.SelectedProfileId;
            _db.Skills.Add(vm.NewSkills);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(SkillIndex), new { userProfileId = vm.SelectedProfileId});
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("DeleteSkill")]
        public async Task<IActionResult> DeleteSkill(Guid id, Guid profileId)
        {
            var e = await _db.Skills.FindAsync(id);
            if (e != null) { _db.Skills.Remove(e); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard), new {id = profileId});
        }

        [HttpGet("Certification")]
        public async Task<IActionResult> Certification()
        {
            var viewModel = new CertificationViewModel
            {
                Profiles = await _db.UserProfiles.OrderByDescending(o => o.Id).ToListAsync()
            };
            
            return View(viewModel);
        }

        [HttpGet("CertificationIndex")]
        public async Task<IActionResult> CertificationIndex(Guid userProfileId)
        {
            var profile = await _db.UserProfiles.Where(w => w.Id == userProfileId).ToListAsync();
            var certifications = await _db.Certifications.Where(W => W.UserProfileId == userProfileId).ToListAsync();
            NewCertificationViewModel viewModel = new NewCertificationViewModel
            {
                Profile = profile[0],
                Certifications = certifications
            };
            return View(viewModel);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("AddCertification")]
        public async Task<IActionResult> AddCertification(CertificationViewModel vm)
        {
            vm.NewCertifications.UserProfileId = vm.SelectedProfileId;
            _db.Certifications.Add(vm.NewCertifications);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(CertificationIndex), new { userProfileId = vm.SelectedProfileId});
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("DeleteCertification")]
        public async Task<IActionResult> DeleteCertification(Guid id, Guid profileId)
        {
            var e = await _db.Certifications.FindAsync(id);
            if (e != null) { _db.Certifications.Remove(e); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard), new {id = profileId});
        }
        [HttpGet("Language")]
        public async Task<IActionResult> Language()
        {
            var viewModel = new LanguageViewModel
            {
                Profiles = await _db.UserProfiles.OrderByDescending(o => o.Id).ToListAsync()
            };
            
            return View(viewModel);
        }

        [HttpGet("LanguageIndex")]
        public async Task<IActionResult> LanguageIndex(Guid userProfileId)
        {
            var profile = await _db.UserProfiles.Where(w => w.Id == userProfileId).ToListAsync();
            var languages = await _db.Languages.Where(W => W.UserProfileId == userProfileId).ToListAsync();
            NewLanguageViewModel viewModel = new NewLanguageViewModel
            {
                Profile = profile[0],
                Languages = languages
            };
            return View(viewModel);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("AddLanguage")]
        public async Task<IActionResult> AddLanguage(LanguageViewModel vm)
        {
            vm.NewLanguages.UserProfileId = vm.SelectedProfileId;
            _db.Languages.Add(vm.NewLanguages);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(LanguageIndex), new { userProfileId = vm.SelectedProfileId});
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("DeleteLanguage")]
        public async Task<IActionResult> DeleteLanguage(Guid id, Guid profileId)
        {
            var e = await _db.Languages.FindAsync(id);
            if (e != null) { _db.Languages.Remove(e); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard), new {id = profileId});
        }

        [HttpGet("Interest")]
        public async Task<IActionResult> Interest()
        {
            var viewModel = new InterestViewModel
            {
                Profiles = await _db.UserProfiles.OrderByDescending(o => o.Id).ToListAsync()
            };
            
            return View(viewModel);
        }

        [HttpGet("InterestIndex")]
        public async Task<IActionResult> InterestIndex(Guid userProfileId)
        {
            var profile = await _db.UserProfiles.Where(w => w.Id == userProfileId).ToListAsync();
            var interests = await _db.Interests.Where(W => W.UserProfileId == userProfileId).ToListAsync();
            NewInterestViewModel viewModel = new NewInterestViewModel
            {
                Profile = profile[0],
                Interests = interests
            };
            return View(viewModel);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("AddInterest")]
        public async Task<IActionResult> AddInterest(InterestViewModel vm)
        {
            vm.NewInterests.UserProfileId = vm.SelectedProfileId;
            _db.Interests.Add(vm.NewInterests);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(InterestIndex), new { userProfileId = vm.SelectedProfileId});
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("DeleteInterest")]
        public async Task<IActionResult> DeleteInterest(Guid id, Guid profileId)
        {
            var e = await _db.Interests.FindAsync(id);
            if (e != null) { _db.Interests.Remove(e); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard), new {id = profileId});
        }

        [HttpGet("DesiredPosition")]
        public async Task<IActionResult> DesiredPosition()
        {
            var viewModel = new DesiredPositionViewModel
            {
                Profiles = await _db.UserProfiles.OrderByDescending(o => o.Id).ToListAsync()
            };
            
            return View(viewModel);
        }

        [HttpGet("DesiredPositionIndex")]
        public async Task<IActionResult> DesiredPositionIndex(Guid userProfileId)
        {
            var profile = await _db.UserProfiles.Where(w => w.Id == userProfileId).ToListAsync();
            var positions = await _db.DesiredPositions.Where(W => W.UserProfileId == userProfileId).ToListAsync();
            NewDesiredPositionViewModel viewModel = new NewDesiredPositionViewModel
            {
                Profile = profile[0],
                DesiredPositions = positions
            };
            return View(viewModel);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("AddPosition")]
        public async Task<IActionResult> AddPosition(DesiredPositionViewModel vm)
        {
            vm.NewDesiredPositions.UserProfileId = vm.SelectedProfileId;
            _db.DesiredPositions.Add(vm.NewDesiredPositions);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(DesiredPositionIndex), new { userProfileId = vm.SelectedProfileId});
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("DeletePosition")]
        public async Task<IActionResult> DeletePosition(Guid id, Guid profileId)
        {
            var e = await _db.DesiredPositions.FindAsync(id);
            if (e != null) { _db.DesiredPositions.Remove(e); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard), new {id = profileId});
        }

        

        // LLM FEEDBACK (AJAX endpoint)
        [HttpPost]
        [Route("GetFeedback")]
        public async Task<IActionResult> GetFeedback([FromBody] LlmFeedbackRequest req)
        {
            var profile = await LoadFullProfile(req.UserProfileId);
            if (profile == null)
                return Json(new LlmFeedbackResponse {Success = false, Error = "Profile not found."});

            JobOffer? job = null;
            if (req.JobId.HasValue)
                job = await _db.JobOffers.FindAsync(req.JobId.Value);

            var result = await _llm.GetResumeFeedbackAsync(profile, req.Sections, job, req.Model);
            return Json(result);
        }

        private async Task<UserProfile?> LoadFullProfile(Guid id) => 
            await _db.UserProfiles
                .Include(p => p.Experiences)
                .Include(p => p.Educations)
                .Include(p => p.Skills)
                .Include(p => p.Certifications)
                .Include(p => p.Languages)
                .Include(p => p.Interests)
                .Include(p => p.DesiredPositions)
                .Include(p => p.Projects)
                .FirstOrDefaultAsync(p => p.Id == id);
    }
}
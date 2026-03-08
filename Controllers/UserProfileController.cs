using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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

        public UserProfileController(AppDbContext db, OllamaService llm)
        {
            _db = db;
            _llm = llm;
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
        public async Task<IActionResult> WorkExperience()
        {
            var viewModel = new WorkExperienceViewModel
            {
                Profiles = await _db.UserProfiles.OrderByDescending(o => o.Id).ToListAsync()
            };
            
            return View(viewModel);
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
            // Access data via vm.NewExperience and vm.SelectedProfileId
            vm.NewExperience.UserProfileId = vm.SelectedProfileId;
            _db.WorkExperiences.Add(vm.NewExperience);
            await _db.SaveChangesAsync();
            return RedirectToAction("WorkExperienceIndex", new { userProfileId = vm.SelectedProfileId});
        }

        [HttpPost, ValidateAntiForgeryToken]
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
                .FirstOrDefaultAsync(p => p.Id == id);
    }
}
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

namespace JobDeconstructor.Controllers
{
    [Route("[controller]")]
    public class JobOfferController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ITranslationService _translator;
        public JobOfferController(AppDbContext db, ITranslationService translator)
        {
            _db = db;
            _translator = translator;
        }

        [HttpGet("Index")]

        public async Task<IActionResult> Index()
        {
            var jobs = await _db.JobOffers
                .Include(j => j.Requirements)
                .Include(j => j.Persona)
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();
            return View(jobs);
        }

        [Route("Create")]
        public IActionResult Create() => View(new JobOffer());

        [HttpPost, ValidateAntiForgeryToken]
        [Route("Create")]
        public async Task<IActionResult> Create(JobOffer model)
        {
            if (!ModelState.IsValid) return View(model);
            model.Id = Guid.NewGuid();
            model.CreatedAt = DateTime.UtcNow;
            _db.JobOffers.Add(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Route("Translate")]
        public IActionResult Translate() => View(new JobOfferViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("AddTranslate")]
        public async Task<IActionResult> AddTranslate(JobOfferViewModel model)
        {
            if (!ModelState.IsValid)
                return View("Translate", model);

            JobOffer jobOffer = new JobOffer
            {
                Company = model.JobOffer.Company,
                Role = await _translator.TranslateToEnglishAsync(
                    model.JobOffer.Role, 
                    model.OriginalLanguage),

                Location = model.JobOffer.Location,

                FullOffer = await _translator.TranslateToEnglishAsync(
                    model.JobOffer.FullOffer, 
                    model.OriginalLanguage)
            };

            _db.JobOffers.Add(jobOffer);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        [Route("Details")]
        public async Task<IActionResult> Details(Guid id)
        {
            var job = await _db.JobOffers
                .Include(j => j.Requirements)
                .Include(j => j.Persona)
                .FirstOrDefaultAsync(j => j.Id == id);
            if (job == null) return NotFound();
            return View(job);
        }

        [Route("Edit")]
        public async Task<IActionResult> Edit(Guid id)
        {
            var job = await _db.JobOffers.FindAsync(id);
            if (job == null) return NotFound();
            return View(job);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, JobOffer model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            _db.Update(model);
            return RedirectToAction(nameof(Details), new {id});
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var job = await _db.JobOffers.FindAsync(id);
            if (job != null) { _db.JobOffers.Remove(job); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Route("ListJson")]
        public async Task<IActionResult> ListJson()
        {
            var jobs = await _db.JobOffers
                .Select(j => new { j.Id, j.Role, j.Company })
                .ToListAsync();

            return Json(jobs);
        }

        // Requirements

        // JobPersona
    }
}
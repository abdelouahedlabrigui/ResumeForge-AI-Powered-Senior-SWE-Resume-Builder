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

namespace JobDeconstructor.Controllers
{
    [Route("[controller]")]
    public class JobOfferController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ITranslationService _translator;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly OllamaService _ollama;
        private readonly ILogger<JobOfferController> _logger;

        public JobOfferController(
            AppDbContext db,
            ITranslationService translator,
            IHttpClientFactory httpClientFactory,
            OllamaService ollama,
            ILogger<JobOfferController> logger)
        {
            _db = db;
            _translator = translator;
            _httpClientFactory = httpClientFactory;
            _ollama = ollama;
            _logger = logger;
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

        [HttpGet("Search")]
        public async Task<IActionResult> Search(
            string? title,
            string? companyName,
            string? location,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(title)
                && string.IsNullOrWhiteSpace(companyName)
                && string.IsNullOrWhiteSpace(location))
            {
                return BadRequest(new { message = "Enter at least one search term." });
            }

            var query = new List<string>();
            AddQueryParameter(query, "title", title);
            AddQueryParameter(query, "company_name", companyName);
            AddQueryParameter(query, "location", location);

            try
            {
                var client = _httpClientFactory.CreateClient("JobSearchApi");
                using var response = await client.GetAsync(
                    $"jobs/search-jobs?{string.Join("&", query)}",
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(StatusCodes.Status502BadGateway,
                        new { message = "The job search service returned an error." });
                }

                var results = await response.Content.ReadFromJsonAsync<JobSearchResponse>(
                    cancellationToken: cancellationToken);

                return results == null
                    ? StatusCode(StatusCodes.Status502BadGateway,
                        new { message = "The job search service returned an invalid response." })
                    : Json(results);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(StatusCodes.Status504GatewayTimeout,
                    new { message = "The job search service timed out. Please try again." });
            }
            catch (HttpRequestException)
            {
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "The job search service could not be reached." });
            }
            catch (JsonException)
            {
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "The job search service returned an invalid response." });
            }
        }

        private static void AddQueryParameter(List<string> query, string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                query.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value.Trim())}");
            }
        }

        [HttpPost("TranslateDescription")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TranslateDescription(
            [FromBody] JobDescriptionTranslationRequest request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest(new { message = "Enter a job description to translate." });
            }

            var supportedLanguages = new[]
            {
                "auto", "Arabic", "English", "French", "German",
                "Portuguese", "Spanish", "Other"
            };
            if (!supportedLanguages.Contains(request.SourceLanguage, StringComparer.Ordinal))
            {
                return BadRequest(new { message = "Choose a supported source language." });
            }

            try
            {
                await foreach (var chunk in _ollama.TranslateToEnglishStreamAsync(
                    request.Text,
                    request.SourceLanguage,
                    cancellationToken))
                {
                    await WriteTranslationEventAsync(
                        new { type = "chunk", content = chunk },
                        cancellationToken);
                }

                await WriteTranslationEventAsync(
                    new { type = "complete" },
                    cancellationToken);
                return new EmptyResult();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException)
            {
                _logger.LogError(ex, "Failed to translate job description with Ollama.");
                if (!Response.HasStarted)
                {
                    return StatusCode(StatusCodes.Status502BadGateway,
                        new { message = "Ollama could not translate the job description. Check that it is running and qwen3:1.7b is available." });
                }

                await WriteTranslationEventAsync(
                    new { type = "error", message = "Translation stopped because Ollama returned an error." },
                    cancellationToken);
                return new EmptyResult();
            }
        }

        private async Task WriteTranslationEventAsync(object translationEvent, CancellationToken cancellationToken)
        {
            if (!Response.HasStarted)
            {
                Response.ContentType = "application/x-ndjson";
                Response.Headers["Cache-Control"] = "no-cache";
            }

            await Response.WriteAsync(
                JsonSerializer.Serialize(translationEvent) + "\n",
                cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }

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
        [HttpPost("Edit")]
        public async Task<IActionResult> Edit(Guid id, JobOffer model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            _db.Update(model);
            return RedirectToAction(nameof(Details), new {id});
        }

        [HttpPost, ValidateAntiForgeryToken]
        [HttpPost("Delete")]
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
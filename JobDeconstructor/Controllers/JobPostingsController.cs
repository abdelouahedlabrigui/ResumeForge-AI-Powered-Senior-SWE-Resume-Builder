using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using JobDeconstructor.Models;
using JobDeconstructor.Models.Data;

namespace JobDeconstructor.Controllers
{
    [Route("[controller]")]
    public class JobPostingsController : Controller
    {
        private readonly AppDbContext _context;

        public JobPostingsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: JobPostings
        [HttpGet("Index")]
        public async Task<IActionResult> Index(string? searchTerm)
        {
            var query = _context.JobPostings.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var normalizedSearchTerm = searchTerm.Trim();
                query = query.Where(j =>
                    j.Title.Contains(normalizedSearchTerm) ||
                    j.Company.Contains(normalizedSearchTerm) ||
                    j.Location.Contains(normalizedSearchTerm));
            }

            var postings = await query
                .OrderByDescending(j => j.PostedDate)
                .ToListAsync();

            ViewData["SearchTerm"] = searchTerm;
            return View(postings);
        }

        // GET: JobPostings/Create
        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View(new JobPosting());
        }

        // POST: JobPostings/Create
        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(JobPosting jobPosting, bool downloadImmediately = false)
        {
            if (ModelState.IsValid)
            {
                _context.Add(jobPosting);
                await _context.SaveChangesAsync();

                if (downloadImmediately)
                {
                    return RedirectToAction(nameof(DownloadMarkdown), new { id = jobPosting.Id });
                }

                return RedirectToAction(nameof(Index));
            }
            return View(jobPosting);
        }

        // GET: JobPostings/Details/5
        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var job = await _context.JobPostings
                .AsNoTracking()
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
            {
                return NotFound();
            }

            ViewData["Markdown"] = BuildMarkdown(job);
            return View(job);
        }

        // GET: JobPostings/Delete/5
        [HttpGet("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var job = await _context.JobPostings
                .AsNoTracking()
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
            {
                return NotFound();
            }

            return View(job);
        }

        // POST: JobPostings/Delete/5
        [HttpPost("Delete/{id:int}"), ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var job = await _context.JobPostings.FindAsync(id);

            if (job == null)
            {
                return NotFound();
            }

            _context.JobPostings.Remove(job);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: JobPostings/DownloadMarkdown/5
        public async Task<IActionResult> DownloadMarkdown(int id)
        {
            var job = await _context.JobPostings.FindAsync(id);
            if (job == null)
            {
                return NotFound();
            }

            var markdown = BuildMarkdown(job);
            var bytes = Encoding.UTF8.GetBytes(markdown);

            // Create a safe filename like "ai-applied-engineer-acme.md"
            var safeTitle = string.Join("-", job.Title.ToLower().Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries))
                                  .Replace(" ", "-");
            var fileName = $"{safeTitle}.md";

            return File(bytes, "text/markdown", fileName);
        }

        private static string BuildMarkdown(JobPosting job)
        {
            var sb = new StringBuilder();

            sb.AppendLine("---");
            sb.AppendLine($"title: {job.Title}");
            sb.AppendLine($"company: {job.Company}");
            sb.AppendLine($"location: {job.Location}");
            sb.AppendLine($"employment_type: {job.EmploymentType}");
            sb.AppendLine($"posted_date: {job.PostedDate:yyyy-MM-dd}");
            sb.AppendLine($"url: {job.Url}");
            sb.AppendLine("---");
            sb.AppendLine();
            sb.AppendLine($"# {job.Title}");
            sb.AppendLine();
            sb.AppendLine("## Company");
            sb.AppendLine();
            sb.AppendLine("### Overview");
            sb.AppendLine();
            sb.AppendLine(job.CompanyOverview);
            sb.AppendLine();
            sb.AppendLine("### Culture and values");
            sb.AppendLine();
            sb.AppendLine(job.CultureAndValues);
            sb.AppendLine();
            sb.AppendLine("### Industry and expertise");
            sb.AppendLine();
            sb.AppendLine(job.IndustryAndExpertise);
            sb.AppendLine();
            sb.AppendLine("## Role");
            sb.AppendLine();
            sb.AppendLine("### Mission");
            sb.AppendLine();
            sb.AppendLine(job.Mission);
            sb.AppendLine();
            sb.AppendLine("### Responsibilities");
            sb.AppendLine();
            sb.AppendLine(job.Responsibilities);
            sb.AppendLine();
            sb.AppendLine("### Collaboration");
            sb.AppendLine();
            sb.AppendLine(job.Collaboration);
            sb.AppendLine();
            sb.AppendLine("## Requirements");
            sb.AppendLine();
            sb.AppendLine("### Must-have skills");
            sb.AppendLine();
            sb.AppendLine(job.MustHaveSkills);
            sb.AppendLine();
            sb.AppendLine("### Nice-to-have skills");
            sb.AppendLine();
            sb.AppendLine(job.NiceToHaveSkills);
            sb.AppendLine();
            sb.AppendLine("## Benefits and development");
            sb.AppendLine();
            sb.AppendLine(job.BenefitsAndDevelopment);
            sb.AppendLine();
            sb.AppendLine("## Clients and ecosystem");
            sb.AppendLine();
            sb.AppendLine(job.ClientsAndEcosystem);

            return sb.ToString();
        }
    }
}
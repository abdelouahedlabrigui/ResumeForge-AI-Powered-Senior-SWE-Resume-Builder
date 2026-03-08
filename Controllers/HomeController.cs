using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using JobDeconstructor.Models;
using JobDeconstructor.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace JobDeconstructor.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var stats = new
        {
            TotalResumes = await _db.Resumes.CountAsync(),
            TotalAssessments = await _db.AssessmentFeedbacks.CountAsync(),
            AverageScore = await _db.AssessmentFeedbacks.AverageAsync(a => (double?)a.OverallScore) ?? 0
        };
        ViewBag.Stats = stats;
        return View();
    }
}

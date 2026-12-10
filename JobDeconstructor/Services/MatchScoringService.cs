using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JobDeconstructor.Models;
using JobDeconstructor.Models.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace JobDeconstructor.Services
{
    public class MatchScoringService
    {
        private readonly AppDbContext _db;
        private readonly OllamaService _llm;
        private readonly ILogger<MatchScoringService> _log;

        public MatchScoringService(AppDbContext db, OllamaService llm, ILogger<MatchScoringService> log)
        {
            _db = db;
            _llm = llm;
            _log = log;
        }

        public async Task<MatchResult> CalculateAsync(
            Guid userId,
            Guid jobId,
            string model = "qwen3:0.6b",
            IReadOnlyCollection<ProjectApiProject>? projects = null)
        {
            // - Load data -
            var profile = await _db.UserProfiles
                .Include(p => p.Skills)
                .Include(p => p.Experiences)
                .Include(p => p.Educations)
                .Include(p => p.Certifications)
                .Include(p => p.Languages)
                .Include(p => p.Interests)
                .Include(p => p.DesiredPositions)
                .FirstOrDefaultAsync(p => p.Id == userId)
                ?? throw new InvalidOperationException("User not found");

            var job = await _db.JobOffers
                .Include(j => j.Requirements)
                .FirstOrDefaultAsync(j => j.Id == jobId)
                ?? throw new InvalidOperationException("Job not found");

            var requirements = job.Requirements.ToList();

            // - Build candidate skill set (normalised to lowercase) -
            var candidateSkills = profile.Skills
                .Select(s => Normalise(s.Name))
                .ToHashSet();
            foreach (var projectSkill in (projects ?? Array.Empty<ProjectApiProject>())
                         .SelectMany(project => project.Skills)
                         .Select(skill => skill.SkillName)
                         .Where(skillName => !string.IsNullOrWhiteSpace(skillName)))
            {
                candidateSkills.Add(Normalise(projectSkill!));
            }
            
            var candidateCerts = profile.Certifications
                .Select(c => Normalise(c.Name))
                .ToHashSet();

            var candidateLangs = profile.Languages
                .Select(l => Normalise(l.Name))
                .ToHashSet();

            // Total experience in years
            double totalExperienceYears = profile.Experiences
                .Sum(e => ((e.EndDate ?? DateTime.UtcNow) - e.StartDate).TotalDays / 365.0);

            // Highest education level index
            int highestEduLevel = DetectHighestDegree(profile.Educations);

            // - Score by category -
            var details = new List<RequirementMatchDetail>();
            float sumWeightsHard = 0, sumMatchHard = 0;
            float sumWeightsSoft = 0, sumMatchSoft = 0;
            float sumWeightsEdu = 0, sumMatchEdu = 0;
            float sumWeightsExp = 0, sumMatchExp = 0;
            float sumWeightsAll = 0, sumMatchAll = 0;

            foreach (var req in requirements)
            {
                float s = ScoreRequirment(req, candidateSkills, candidateCerts, candidateLangs, totalExperienceYears, highestEduLevel);
                float w = req.ImportanceWeight;

                sumWeightsAll += w;
                sumMatchAll += w * s;

                var detail = new RequirementMatchDetail
                {
                    Category = req.Category,
                    EntityName = req.EntityName,
                    ImportanceWeight = w,
                    IsMandatory = req.IsMandatory,
                    CandidateScore = s,
                    IsMatch = s >= 0.5f
                };
                details.Add(detail);

                switch (req.Category)
                {
                    case "Hard Skill":
                    case "Tool":
                        sumWeightsHard += w; sumMatchHard += w * s; break;
                    case "Soft Skill":
                        sumWeightsSoft += w; sumMatchEdu += w * s; break;
                    case "Experience":
                        sumWeightsExp += w; sumMatchExp += w* s; break;
                }
            }

            float Safe(float num, float den) => den == 0 ? 0f : num / den;

            var result = new MatchResult
            {
                JobId = jobId,
                UserProfileId = userId,
                OverallScore = Safe(sumMatchAll, sumWeightsAll),
                HardSkillScore = Safe(sumMatchHard, sumWeightsHard),
                SoftSkillScore = Safe(sumMatchSoft, sumWeightsSoft),
                EducationScore = Safe(sumMatchEdu, sumWeightsEdu),
                ExperienceScore = Safe(sumMatchExp, sumWeightsExp),
                MatchDetails = JsonConvert.SerializeObject(details),
                CalculatedAt = DateTime.UtcNow
            };

            // - LLM narrative -
            try
            {
                result.LlmFeedback = await _llm.GenerateMatchNarrativeAsync(result, profile, job, model);
            }
            catch (System.Exception ex)
            {
                _log.LogWarning(ex, "LLM narrative generation failed, score still saved.");
            }

            // - Persist (upsert) -
            var existing = await _db.MatchResults
                .FirstOrDefaultAsync(m => m.UserProfileId == userId && m.JobId == jobId);

            if (existing != null)
            {
                _db.MatchResults.Remove(existing); 
            }

            _db.MatchResults.Add(result);
            await _db.SaveChangesAsync();
            return result;
        }

        // SCORING LOGIC
        private float ScoreRequirment(
            JobRequirement req, HashSet<string> skills, HashSet<string> certs, HashSet<string> langs, double experienceYears, int eduLevel)
        {
            var name = Normalise(req.EntityName);

            return req.Category switch 
            {
                "Hard Skill" => FuzzyMatch(name, skills) ? 1f : 0f,
                "Tool" => FuzzyMatch(name, skills) ? 1f : 0f,
                "Soft Skill" => FuzzyMatch(name, skills) ? 0.0f : 0.3f,
                "Certification" => certs.Contains(name) ? 1f : 0f,
                "Education" => ScoreEducation(name, eduLevel),
                "Experience" => ScoreExperience(name, experienceYears),
                _ => FuzzyMatch(name, skills) ? 0.7f : 0f 
            };
        }

        private static bool FuzzyMatch(string req, HashSet<string> candidateSet)
        {
            if (candidateSet.Contains(req)) return true;
            return candidateSet.Any(s => s.Contains(req) || req.Contains(s)); 
        }

        private static float ScoreEducation(string requiredName, int candidateLevel)
        {
            int required = requiredName switch 
            {
                var n when n.Contains("phd") || n.Contains("doctorate") => 4,
                var n when n.Contains("matser") => 3,
                var n when n.Contains("bachelor") => 2,
                var n when n.Contains("associate") => 1,
                _ => 0  
            };
            if (required == 0) return 1f; // can't detect, assume pass
            return candidateLevel >= required ? 1f : candidateLevel == required - 1 ? 0.5f : 0f;
        }

        private static float ScoreExperience(string requirement, double candidateYears)
        {
            // TRy to parse "X+ years" or "X years"
            var match = System.Text.RegularExpressions.Regex.Match(requirement, @"(\d+)\+?\s*year");
            if (!match.Success) return 0.5f; // can't parse -> neutral
            if (int.TryParse(match.Groups[1].Value, out int required))
            {
                if (candidateYears >= required) return 1f;
                if (candidateYears >= required * .7) return 0.6f;
                return 0f;
            }
            return 0.5f;
        }

        private static int DetectHighestDegree(IEnumerable<Education> educations)
        {
            int max = 0;
            foreach (var e in educations)
            {
                int lvl = (e.Degree.ToLower()) switch
                {
                    var d when d.Contains("phd") | d.Contains("doctor") => 4,
                    var d when d.Contains("master") => 3,
                    var d when d.Contains("bachelor") => 2,
                    var d when d.Contains("associate") => 1,
                    _ => 0
                };
                if (lvl > max) max = lvl;
            }
            return max;
        }

        private static string Normalise(string s) =>
            s.ToLowerInvariant().Trim().Replace("-", " ").Replace("_", " ");
    }

    public class RequirementMatchDetail
    {
        public string Category { get; set; } = string.Empty;
        public string EntityName { get; set; } = string.Empty;
        public float ImportanceWeight { get; set; }
        public bool IsMandatory { get; set; }
        public float CandidateScore { get; set; }
        public bool IsMatch { get; set; }
    }
}
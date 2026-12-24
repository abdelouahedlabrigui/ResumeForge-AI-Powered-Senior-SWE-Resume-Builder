using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    public class JobPosting
    {
        public int Id { get; set; }

        // --- Frontmatter ---
        [Required]
        [Display(Name = "Job Title")]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Company { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        [Display(Name = "Employment Type")]
        public string EmploymentType { get; set; } = string.Empty;

        [Display(Name = "Posted Date")]
        [DataType(DataType.Date)]
        public DateTime PostedDate { get; set; } = DateTime.Today;

        [Url]
        [Display(Name = "Job URL")]
        public string Url { get; set; } = string.Empty;

        // --- Company ---
        [Display(Name = "Overview")]
        public string CompanyOverview { get; set; } = string.Empty;

        [Display(Name = "Culture and values")]
        public string CultureAndValues { get; set; } = string.Empty;

        [Display(Name = "Industry and expertise")]
        public string IndustryAndExpertise { get; set; } = string.Empty;

        // --- Role ---
        public string Mission { get; set; } = string.Empty;
        public string Responsibilities { get; set; } = string.Empty;
        public string Collaboration { get; set; } = string.Empty;

        // --- Requirements ---
        [Display(Name = "Must-have skills")]
        public string MustHaveSkills { get; set; } = string.Empty;

        [Display(Name = "Nice-to-have skills")]
        public string NiceToHaveSkills { get; set; } = string.Empty;

        // --- Other ---
        [Display(Name = "Benefits and development")]
        public string BenefitsAndDevelopment { get; set; } = string.Empty;

        [Display(Name = "Clients and ecosystem")]
        public string ClientsAndEcosystem { get; set; } = string.Empty;
    }
}
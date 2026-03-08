using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    [Table("job_persona")]
    public class JobPersona
    {
        [Key, Column("job_id")]
        public Guid JobId { get; set; }

        [Column("tone"), MaxLength(100)]
        public string Tone { get; set; } = string.Empty;

        [Column("primary_mission")]
        public string? PrimaryMission { get; set; }

        [Column("company_values")]
        public string? CompanyValues { get; set; }

        [Column("implicit_priorities")]
        public string? ImplicitPriotities { get; set; }

        [Column("ideal_candiate_summary")]
        public string? IdealCandidateSummary { get; set; }

        [Column("analyzed_at")]
        public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(JobId))]
        public JobOffer JobOffer { get; set; } = null!; 
    }
}
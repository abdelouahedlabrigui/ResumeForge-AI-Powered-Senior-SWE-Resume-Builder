using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models
{
    [Table("job_offer")]
    public class JobOffer
    {
        [Key, Column("id")]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Column("company"), MaxLength(200)]
        public string Company { get; set; } = string.Empty;

        [Column("role"), MaxLength(200)]
        public string Role { get; set; } = string.Empty;

        [Column("location"), MaxLength(200)]
        public string? Location { get; set; }

        [Column("full_offer")]
        public string FullOffer { get; set; } = string.Empty;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<JobRequirement> Requirements { get; set; } = new List<JobRequirement>();
        public JobPersona? Persona { get; set; }
        public ICollection<MatchResult> MatchResults { get; set; } = new List<MatchResult>();
    }

    public class JobOfferViewModel
    {
        public string OriginalLanguage { get; set; } = string.Empty;
        public JobOffer JobOffer { get; set; } = new();
    }
}
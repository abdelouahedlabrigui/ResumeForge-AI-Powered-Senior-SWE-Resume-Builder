using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    [Table("job_requirements")]
    public class JobRequirement
    {
        [Key, Column("requirement_id")]
        public Guid RequirementId { get; set; } = Guid.NewGuid();

        [Column("job_id")]
        public Guid JobId { get; set; }

        [Column("category"), MaxLength(50)]
        public string Category { get; set; } = string.Empty;

        [Column("entity_name"), MaxLength(200)]
        public string EntityName { get; set; } = string.Empty;

        [Column("importance_weight")]
        public float ImportanceWeight { get; set; } = 0.5f;

        [Column("is_mendatory")]
        public bool IsMandatory { get; set; }

        [Column("context")]
        public string? Context { get; set; }

        [ForeignKey(nameof(JobId))]
        public JobOffer JobOffer { get; set; } = null!;

    }
}
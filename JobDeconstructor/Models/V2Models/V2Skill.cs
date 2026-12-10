using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class V2Skill
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey("Resume")]
        public int ResumeId { get; set; }
        public V2Resume? Resume { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;

        public SkillCategory Category { get; set; } = SkillCategory.Technical;
        public ProficiencyLevel Proficiency { get; set; } = ProficiencyLevel.Proficient;
        public int YearsOfExperience { get; set; }
    }
}
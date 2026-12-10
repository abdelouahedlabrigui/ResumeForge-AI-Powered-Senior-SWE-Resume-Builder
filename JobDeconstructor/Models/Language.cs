using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    public class Language
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserProfileId { get; set; }

        [Required, MaxLength(80)] public string Name { get; set; } = string.Empty;
        [MaxLength(50)] public string Proficiency { get; set; } = "Conversational";
        // Native / Professional / Conversational / Elemnetary (CEFR-friendly)

        [ForeignKey(nameof(UserProfileId))]
        public UserProfile UserProfile { get; set; } = null!;
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace JobDeconstructor.Models
{
    public class LlmFeedbackRequest
    {
        public Guid UserProfileId { get; set; }
        public Guid? JobId { get; set; }
        public List<string> Sections { get; set; } = new();
        [MaxLength(50)] public string Model { get; set; } = "qwen3:0.6b";
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models
{
    public class LlmFeedbackResponse
    {
        public string Feedback { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string? Error { get; set; }
    }
}
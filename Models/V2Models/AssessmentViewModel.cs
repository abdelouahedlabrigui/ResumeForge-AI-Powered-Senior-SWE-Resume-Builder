using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class AssessmentViewModel
    {
        public V2Resume Resume { get; set; } = new();
        public List<AssessmentFeedback> FeedbackHistory { get; set; } = new();
        public AssessmentFeedback? LatestFeedback { get; set; }
        public List<ScoreHistoryPoint> ScoreHistory { get; set; } = new();
    }
}
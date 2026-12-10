using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class ScoreHistoryPoint
    {
        public int Iteration { get; set; }
        public int Score { get; set; }
        public DateTime Date { get; set; }
    }
}
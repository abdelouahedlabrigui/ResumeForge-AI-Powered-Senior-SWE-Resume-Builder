using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models
{
    public class ParsedRequirment
    {
        public string Name { get; set; } = string.Empty;
        public float ImportanceWeight { get; set; } = 0.5f;
        public bool IsMandatory { get; set; }
        public string? Context { get; set; }
    }
}
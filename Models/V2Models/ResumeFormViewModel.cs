using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models.V2Models
{
    public class ResumeFormViewModel
    {
        public V2Resume Resume { get; set; } = new();
        public List<V2WorkExperience> WorkExperiences { get; set; } = new();
        public List<V2Education> Educations { get; set; } = new();
        public List<V2Skill> Skills { get; set; } = new();
        public List<V2Certification> Certifications { get; set; } = new();
        public List<V2Reference> References { get; set; } = new();
        public IFormFile? ProfileImage { get; set; }
    }
}
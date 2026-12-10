using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JobDeconstructor.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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
        public List<V2Project> Projects { get; set; } = new();
        public List<V2Language> Languages { get; set; } = new();
        public List<V2Interest> Interests { get; set; } = new();
        public List<V2DesiredPosition> DesiredPositions { get; set; } = new();
        [BindNever]
        public List<UserProfile> ProfileSources { get; set; } = new();
        public IFormFile? ProfileImage { get; set; }
    }
}
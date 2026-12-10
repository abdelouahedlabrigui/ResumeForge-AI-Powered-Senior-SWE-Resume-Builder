using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Models
{
//     public class JobRequirementsViewModel
//     {
//         public List<JobOffer> JobOffers { get; set; } = new();

//         public Guid JobId { get; set; }
//         public JobOffer JobOffer { get; set; } = new();
//     }

//     public class NewJobRequirementViewModel
//     {
//         public JobOffer JobOffer { get; set; } = new();
//         public List<JobRequirement> JobRequirements { get; set; } = new();
//     }

    public class WorkExperienceViewModel
    {
        // For the List/Table
        public List<UserProfile> Profiles { get; set; } = new();

        // For the "Add Experience" Form
        // This allows us to target a specific profile for the new experience
        public Guid SelectedProfileId { get; set; }
        public WorkExperience NewExperience { get; set; } = new();
    }

    public class WorkExperienceDraftRequest
    {
        public Guid UserProfileId { get; set; }
        public int ProjectId { get; set; }
        public List<int> ExperienceIndices { get; set; } = new();
        public List<int> OutcomeIndices { get; set; } = new();
        public string Model { get; set; } = string.Empty;
    }

    public class NewExperienceViewModel
    {
        public UserProfile Profile { get; set; } = new();
        public List<WorkExperience> WorkExperiences { get; set; } = new();
    }

    public class EducationViewModel {
        public List<UserProfile> Profiles { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public Education NewEducations { get; set; } = new();
    }

    public class NewEducationViewModel {
        public UserProfile Profile { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public List<Education> Educations { get; set; } = new();
    }
    

    public class SkillViewModel {
        public List<UserProfile> Profiles { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public Skill NewSkills { get; set; } = new();

    }
    public class NewSkillViewModel {
        public UserProfile Profile { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public List<Skill> Skills { get; set; } = new();

    }
    public class CertificationViewModel {
        public List<UserProfile> Profiles { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public Certification NewCertifications { get; set; } = new();

    }
    public class NewCertificationViewModel {
        public UserProfile Profile { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public List<Certification> Certifications { get; set; } = new();

    }
    public class LanguageViewModel {
        public List<UserProfile> Profiles { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public Language NewLanguages { get; set; } = new();

    }
    public class NewLanguageViewModel {
        public UserProfile Profile { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public List<Language> Languages { get; set; } = new();

    }
    public class InterestViewModel {
        public List<UserProfile> Profiles { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public Interest NewInterests { get; set; } = new();

    }
    public class NewInterestViewModel {
        public UserProfile Profile { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public List<Interest> Interests { get; set; } = new();

    }
    public class DesiredPositionViewModel {
        public List<UserProfile> Profiles { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public DesiredPosition NewDesiredPositions { get; set; } = new();

    }
    public class NewDesiredPositionViewModel {
        public UserProfile Profile { get; set; } = new();

        public Guid SelectedProfileId { get; set; }
        public List<DesiredPosition> DesiredPositions { get; set; } = new();

    }

    public class RequirementsViewModel
    {
        
    }

    public class NewRequirementsViewModel
    {
        public List<JobOffer> JobOffers { get; set; } = new();
        public JobOffer NewJobOffer { get; set; } = new();
    }

    // http://localhost:5160/UserProfile/WorkExperience
    // http://localhost:5160/UserProfile/Education
    // http://localhost:5160/UserProfile/Skill
    // http://localhost:5160/UserProfile/Certification
    // http://localhost:5160/UserProfile/Language
    // http://localhost:5160/UserProfile/Interest
    // http://localhost:5160/UserProfile/DesiredPosition
}
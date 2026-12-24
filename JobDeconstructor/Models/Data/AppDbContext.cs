using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JobDeconstructor.Models.V2Models;
using Microsoft.EntityFrameworkCore;

namespace JobDeconstructor.Models.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

        public DbSet<V2Resume> Resumes { get; set; }
        public DbSet<V2WorkExperience> V2WorkExperiences { get; set; }
        public DbSet<V2Education> V2Educations { get; set; }
        public DbSet<V2Skill> V2Skills { get; set; }
        public DbSet<V2Certification> V2Certifications { get; set; }
        public DbSet<V2Reference> V2References { get; set; }
        public DbSet<V2Project> V2Projects { get; set; }
        public DbSet<V2Language> V2Languages { get; set; }
        public DbSet<V2Interest> V2Interests { get; set; }
        public DbSet<V2DesiredPosition> V2DesiredPositions { get; set; }
        public DbSet<AssessmentFeedback> AssessmentFeedbacks { get; set; } 

        // Resume / User
        public DbSet<UserProfile> UserProfiles { get; set; }
        public DbSet<WorkExperience> WorkExperiences { get; set; }
        public DbSet<Education> Educations { get; set; }
        public DbSet<Skill> Skills { get; set; }
        public DbSet<Certification> Certifications { get; set; }
        public DbSet<Language> Languages { get; set; }
        public DbSet<Interest> Interests { get; set; }
        public DbSet<DesiredPosition> DesiredPositions { get; set; }
        public DbSet<Project> Projects { get; set; }

        // Job offer / analysis
        public DbSet<JobOffer> JobOffers { get; set; }
        public DbSet<JobRequirement> JobRequirements { get; set; }
        public DbSet<JobPersona> JobPersonas { get; set; }
        public DbSet<MatchResult> MatchResults { get; set; }

        public DbSet<JobPosting> JobPostings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2WorkExperiences)
                .WithOne(w => w.Resume)
                .HasForeignKey(w => w.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2Educations)
                .WithOne(w => w.Resume)
                .HasForeignKey(w => w.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2Skills)
                .WithOne(w => w.Resume)
                .HasForeignKey(w => w.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2Certifications)
                .WithOne(w => w.Resume)
                .HasForeignKey(w => w.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2References)
                .WithOne(w => w.Resume)
                .HasForeignKey(w => w.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2Projects)
                .WithOne(project => project.Resume)
                .HasForeignKey(project => project.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2Languages)
                .WithOne(language => language.Resume)
                .HasForeignKey(language => language.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2Interests)
                .WithOne(interest => interest.Resume)
                .HasForeignKey(interest => interest.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2DesiredPositions)
                .WithOne(position => position.Resume)
                .HasForeignKey(position => position.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<V2Resume>()
                .HasMany(r => r.V2AssessmentFeedbacks)
                .WithOne(w => w.Resume)
                .HasForeignKey(w => w.ResumeId)
                .OnDelete(DeleteBehavior.Cascade);

            // - JobPersona 1-to-1 with JobOffer -
            modelBuilder.Entity<JobPersona>()
                .HasOne(p => p.JobOffer)
                .WithOne(j => j.Persona)
                .HasForeignKey<JobPersona>(p => p.JobId);

            // - Indexes -
            modelBuilder.Entity<JobRequirement>()
                .HasIndex(r => new { r.JobId, r.Category });

            modelBuilder.Entity<MatchResult>()
                .HasIndex(m => new { m.UserProfileId, m.JobId });
            
            modelBuilder.Entity<Skill>()
                .HasIndex(s => new { s.UserProfileId, s.Category });

            // - UserProfile -> cascade deletes -
            modelBuilder.Entity<UserProfile>()
                .HasMany(u => u.Experiences)
                .WithOne(e => e.UserProfile)
                .HasForeignKey(e => e.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserProfile>()
                .HasMany(u => u.Educations)
                .WithOne(e => e.UserProfile)
                .HasForeignKey(e => e.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserProfile>()
                .HasMany(u => u.Skills)
                .WithOne(s => s.UserProfile)
                .HasForeignKey(s => s.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserProfile>()
                .HasMany(u => u.Certifications)
                .WithOne(c => c.UserProfile)
                .HasForeignKey(c => c.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserProfile>()
                .HasMany(u => u.Languages)
                .WithOne(l => l.UserProfile)
                .HasForeignKey(l => l.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserProfile>()
                .HasMany(u => u.Interests)
                .WithOne(i => i.UserProfile)
                .HasForeignKey(i => i.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserProfile>()
                .HasMany(u => u.DesiredPositions)
                .WithOne(d => d.UserProfile)
                .HasForeignKey(d => d.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserProfile>()
                .HasMany(u => u.Projects)
                .WithMany(p => p.UserProfiles)
                .UsingEntity<Dictionary<string, object>>(
                    "UserProfileProjects",
                    right => right.HasOne<Project>().WithMany().HasForeignKey("ProjectId")
                        .OnDelete(DeleteBehavior.Cascade),
                    left => left.HasOne<UserProfile>().WithMany().HasForeignKey("UserProfileId")
                        .OnDelete(DeleteBehavior.Cascade),
                    join =>
                    {
                        join.HasKey("UserProfileId", "ProjectId");
                        join.ToTable("UserProfileProjects");
                    });
        }
    }
}
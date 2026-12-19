using IskoLink.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<SupportMessage> SupportMessages { get; set; }
        public DbSet<Scholarship> Scholarships { get; set; }
        public DbSet<Application> Applications { get; set; }
        public DbSet<ApplicationDocument> ApplicationDocuments { get; set; }
        public DbSet<ScholarshipRequirement> ScholarshipRequirements { get; set; }

        // Keep historical applications linked to their original scholarship.
        public IQueryable<Scholarship> ListedScholarships =>
            Scholarships.Where(s => !s.IsDeleted);

        // Restrict applicant access without removing records from the admin workspace.
        public IQueryable<Application> ApplicantApplications(string? userId) =>
            Applications.Where(a =>
                a.ApplicantId == userId &&
                a.Scholarship.IsActive &&
                !a.Scholarship.IsDeleted);

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Unique Student Number (only when provided)
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.StudentNumber)
                .IsUnique()
                .HasFilter("[StudentNumber] IS NOT NULL");

            // Scholarship -> ScholarshipRequirement (Cascade)
            builder.Entity<ScholarshipRequirement>()
                .HasOne(r => r.Scholarship)
                .WithMany(s => s.Requirements)
                .HasForeignKey(r => r.ScholarshipId)
                .OnDelete(DeleteBehavior.Cascade);

            // Application -> ApplicationDocument (Cascade)
            builder.Entity<ApplicationDocument>()
                .HasOne(d => d.Application)
                .WithMany(a => a.Documents)
                .HasForeignKey(d => d.ApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Scholarship -> Application (Restrict)
            builder.Entity<Application>()
                .HasOne(a => a.Scholarship)
                .WithMany(s => s.Applications)
                .HasForeignKey(a => a.ScholarshipId)
                .OnDelete(DeleteBehavior.Restrict);

            // ApplicationUser -> Application (Restrict)
            builder.Entity<Application>()
                .HasOne(a => a.Applicant)
                .WithMany(u => u.Applications)
                .HasForeignKey(a => a.ApplicantId)
                .OnDelete(DeleteBehavior.Restrict);

            // ScholarshipRequirement -> ApplicationDocument (Restrict)
            builder.Entity<ApplicationDocument>()
                .HasOne(d => d.Requirement)
                .WithMany(r => r.Documents)
                .HasForeignKey(d => d.RequirementId)
                .OnDelete(DeleteBehavior.Restrict);

            // One application per student per scholarship
            builder.Entity<Application>()
                .HasIndex(a => new { a.ApplicantId, a.ScholarshipId })
                .IsUnique();

            // One upload per requirement per application
            builder.Entity<ApplicationDocument>()
                .HasIndex(d => new { d.ApplicationId, d.RequirementId })
                .IsUnique();
        }
    }
}
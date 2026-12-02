using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace ScholarshipApi.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Scholarship> Scholarships => Set<Scholarship>();
    public DbSet<ScholarshipApplication> Applications => Set<ScholarshipApplication>();
    public DbSet<ApplicationDocument> Documents => Set<ApplicationDocument>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<ApplicationUser>().HasIndex(u => u.StudentIdNumber).IsUnique();   // no duplicate student IDs

        b.Entity<Scholarship>(e =>
        {
            e.Property(s => s.GwaRequirement).HasPrecision(3, 2);
            // DB-level safety net: slots can never go negative or exceed the total.
            e.ToTable(t => t.HasCheckConstraint("CK_Scholarship_Slots", "[AvailableSlots] >= 0 AND [AvailableSlots] <= [TotalSlots]"));
        });

        b.Entity<ScholarshipApplication>(e =>
        {
            e.HasIndex(a => new { a.ScholarshipId, a.ApplicantId }).IsUnique();         // one application per scholarship
            e.HasOne(a => a.Scholarship).WithMany(s => s.Applications)
                .HasForeignKey(a => a.ScholarshipId).OnDelete(DeleteBehavior.Restrict);  // keep history
            e.HasOne(a => a.Applicant).WithMany(u => u.Applications)
                .HasForeignKey(a => a.ApplicantId).OnDelete(DeleteBehavior.Cascade);
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<ApplicationDocument>()
            .HasOne(d => d.Application).WithMany(a => a.Documents)
            .HasForeignKey(d => d.ApplicationId).OnDelete(DeleteBehavior.Cascade);
    }
}

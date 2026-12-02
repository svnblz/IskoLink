using System.ComponentModel.DataAnnotations;

namespace ScholarshipApi.Models;

public class ScholarshipApplication : BaseEntity
{
    public int ScholarshipId { get; set; }
    public Scholarship? Scholarship { get; set; }

    [Required] public string ApplicantId { get; set; } = string.Empty;
    public ApplicationUser? Applicant { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;

    [StringLength(1000)] public string? ReviewerNotes { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedById { get; set; }

    [Timestamp] public byte[]? RowVersion { get; set; }   // stops two admins processing the same application

    public ICollection<ApplicationDocument> Documents { get; set; } = new List<ApplicationDocument>();
}

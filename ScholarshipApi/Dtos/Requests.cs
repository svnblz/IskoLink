using System.ComponentModel.DataAnnotations;

namespace ScholarshipApi.Dtos;

public class ResendConfirmationRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
}

public class CreateStaffRequest
{
    [Required, StringLength(120)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8)] public string TemporaryPassword { get; set; } = "";
}

public class ScholarshipRequest : IValidatableObject
{
    public int Id { get; set; }   // set from the route on update
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Required, StringLength(150)] public string Provider { get; set; } = "";
    [Required, StringLength(50)] public string Category { get; set; } = "Academic";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [Required, StringLength(200)] public string Benefit { get; set; } = "";
    [StringLength(2000)] public string? Requirements { get; set; }
    [Range(1.0, 5.0)] public decimal? GwaRequirement { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? Deadline { get; set; }
    [Range(1, 100000)] public int TotalSlots { get; set; } = 10;
    public bool IsVerified { get; set; }
    public bool IsFeatured { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (StartDate.HasValue && Deadline.HasValue && Deadline.Value.Date < StartDate.Value.Date)
            yield return new ValidationResult("Deadline must be on or after the start date.", new[] { nameof(Deadline) });
    }
}

public class SetActiveRequest { public bool IsActive { get; set; } }

public class SubmitApplicationRequest
{
    [Range(1, int.MaxValue)] public int ScholarshipId { get; set; }
    public List<IFormFile> Documents { get; set; } = new();
}

public class StatusUpdateRequest
{
    [Required] public ApplicationStatus Status { get; set; }
    [StringLength(1000)] public string? Notes { get; set; }
}

public class ApplicationFilter
{
    public ApplicationStatus? Status { get; set; }
    public int? ScholarshipId { get; set; }
    public string? Search { get; set; }   // applicant name / email / student ID
}

using System.ComponentModel.DataAnnotations;
using IskoLink.Models;
using Microsoft.AspNetCore.Http;

namespace IskoLink.ViewModels;

public class CreateStaffViewModel
{
    [Required, StringLength(120)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    public string TemporaryPassword { get; set; } = "";
}

public class ScholarshipFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Required, StringLength(150)] public string Provider { get; set; } = "";
    [Required, StringLength(50)] public string Category { get; set; } = "Academic";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [Required, StringLength(200)] public string Benefit { get; set; } = "";
    [StringLength(2000)] public string? Requirements { get; set; }
    [Range(1.0, 5.0)] public decimal? GwaRequirement { get; set; }
    [DataType(DataType.Date)] public DateTime? StartDate { get; set; }
    [DataType(DataType.Date)] public DateTime? Deadline { get; set; }
    [Range(1, 100000)] public int TotalSlots { get; set; } = 10;
    public bool IsVerified { get; set; }
    public bool IsFeatured { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (StartDate.HasValue && Deadline.HasValue && Deadline.Value.Date < StartDate.Value.Date)
            yield return new ValidationResult("Deadline must be on or after the start date.", new[] { nameof(Deadline) });
    }
}

public class ApplyViewModel
{
    public int ScholarshipId { get; set; }
    public string ScholarshipName { get; set; } = "";
    public string? Requirements { get; set; }

    [Required(ErrorMessage = "Upload at least one required document.")]
    public List<IFormFile> Documents { get; set; } = new();
}

public class ApplicationFilter
{
    public ApplicationStatus? Status { get; set; }
    public int? ScholarshipId { get; set; }
    public string? Search { get; set; }
}

public class DashboardViewModel
{
    public Dictionary<ApplicationStatus, int> StatusCounts { get; set; } = new();
    public List<Scholarship> Scholarships { get; set; } = new();
}

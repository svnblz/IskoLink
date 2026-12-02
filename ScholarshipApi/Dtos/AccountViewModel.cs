using System.ComponentModel.DataAnnotations;

namespace ScholarshipApi.Dtos;

/// <summary>Body of POST /api/account/register. FirstName + LastName are stored together as ApplicationUser.FullName;
/// StudentNumber is stored as ApplicationUser.StudentIdNumber.</summary>
public class RegisterViewModel
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Student number is required.")]
    [RegularExpression(@"^\d{4}-\d{5}$", ErrorMessage = "Student number must look like 2024-12345.")]
    public string StudentNumber { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Body of POST /api/account/login.</summary>
public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

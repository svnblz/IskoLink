
using System.ComponentModel.DataAnnotations;

namespace IskoLink.ViewModels;

public class AdminRegistrationViewModel
{
    [Required, MaxLength(100), Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100), Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the admin setup key."),
     DataType(DataType.Password)]
    public string SetupKey { get; set; } = string.Empty;
}
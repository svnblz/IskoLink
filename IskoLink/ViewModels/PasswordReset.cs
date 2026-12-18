using System.ComponentModel.DataAnnotations;
namespace IskoLink.ViewModels;

public class PasswordReset
{
    [Required] public string Id { get; set; } = "";
    [Required] public string Code { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
using System.ComponentModel.DataAnnotations;
using IskoLink.Models;

namespace IskoLink.ViewModels;

public class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public class StudentCredentials
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Compare(nameof(Password)), DataType(DataType.Password)] public string? ConfirmPassword { get; set; }
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class ProfileFields
{
    [Required, MaxLength(100)] public string FirstName { get; set; } = "";
    [Required, MaxLength(100)] public string LastName { get; set; } = "";
    [MaxLength(20)] public string? StudentNumber { get; set; }
    public Dictionary<string,string?> Details { get; set; } = new();
    public static readonly string[][] Sections = [
        ["Middle name","Suffix","Date of birth","Sex","Contact number","Province","City or municipality","Barangay","Street and house number"],
        ["School or university","Course or program","Year level","General weighted average","Expected graduation year"],
        ["Household monthly income","Number of family members","Parent or guardian name","Parent or guardian occupation","Special categories"]
    ];
}

public record Notice(DateTime Date, string Title, string Text, string Category, int? ApplicationId);
public record Inbox(List<Notice> Items, DateTime? ReadAt);

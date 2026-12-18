using System.ComponentModel.DataAnnotations;
using System.Text.Json;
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

public class StudentRegistration : StudentCredentials
{
    [Required, MaxLength(100), Display(Name = "First name")] public string FirstName { get; set; } = "";
    [Required, MaxLength(100), Display(Name = "Last name")] public string LastName { get; set; } = "";
    [Required, Range(1, 120)] public int? Age { get; set; }
    [Required, RegularExpression("^(Female|Male|Other|Prefer not to say)$")] public string Sex { get; set; } = "";
}

public class ProfileFields
{
    [Required, MaxLength(100)] public string FirstName { get; set; } = "";
    [Required, MaxLength(100)] public string LastName { get; set; } = "";
    public int? ApplicationId { get; set; }
    [MaxLength(20)] public string? StudentNumber { get; set; }
    public Dictionary<string,string?> Details { get; set; } = new();
    public static bool Optional(string field) => field is "Middle name" or "Suffix" or "Special categories";
    public static readonly string[][] Sections = [
        ["Middle name","Suffix","Date of birth","Sex","Contact number","Province","City or municipality","Barangay","Street and house number"],
        ["School or university","Course or program","Year level","General weighted average","Expected graduation year"],
        ["Household monthly income","Number of family members","Parent or guardian name","Parent or guardian occupation","Special categories"]
    ];

    public static ProfileFields FromUser(ApplicationUser user) => new()
    {
        FirstName = user.StudentProfile == null && user.FirstName == "New" ? "" : user.FirstName,
        LastName = user.StudentProfile == null && user.LastName == "Student" ? "" : user.LastName,
        StudentNumber = user.StudentNumber,
        Details = JsonSerializer.Deserialize<Dictionary<string,string?>>(user.StudentProfile ?? "{}") ?? new()
    };

    public int? AgeFromBirthDate()
    {
        if (!DateOnly.TryParseExact(Details.GetValueOrDefault("Date of birth"), "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var birth)) return null;
        var today = DateOnly.FromDateTime(ScholarshipDeadline.Today);
        var age = today.Year - birth.Year;
        if (birth.AddYears(age) > today) age--;
        return age is >= 1 and <= 120 ? age : null;
    }

    public static readonly string[] RequiredDetails = Sections.SelectMany(section => section)
        .Where(field => !Optional(field)).ToArray();

    public IEnumerable<string> MissingFields()
    {
        if (string.IsNullOrWhiteSpace(FirstName)) yield return "First name";
        if (string.IsNullOrWhiteSpace(LastName)) yield return "Last name";
        if (string.IsNullOrWhiteSpace(StudentNumber)) yield return "Student ID number";
        foreach (var field in RequiredDetails)
            if (string.IsNullOrWhiteSpace(Details.GetValueOrDefault(field)) ||
                (field == "Date of birth" && AgeFromBirthDate() == null)) yield return field;
    }

    public static bool Complete(ApplicationUser user) => !FromUser(user).MissingFields().Any();
    public const string CompletionNotice = "Complete your Student account before uploading or submitting scholarship documents.";
}

public record Notice(DateTime Date, string Title, string Text, string Category, int? ApplicationId);
public record Inbox(List<Notice> Items, DateTime? ReadAt);

public record StudentApplicationsViewModel(List<Application> Applications, List<Scholarship> Opportunities);

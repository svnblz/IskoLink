using System.ComponentModel.DataAnnotations;

namespace ScholarshipApi.Models;

/// <summary>Extends IdentityUser (INHERITANCE) - password hash, email, roles come from the base class.</summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(20)]
    public string? StudentIdNumber { get; set; }   // null for staff accounts

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    public ICollection<ScholarshipApplication> Applications { get; set; } = new List<ScholarshipApplication>();
}

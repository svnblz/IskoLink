
using System.ComponentModel.DataAnnotations;

namespace IskoLink.Models
{
    public class Application
    {
        public int ApplicationId { get; set; }

        [Required]
        public string ApplicantId { get; set; } = string.Empty;

        public int ScholarshipId { get; set; }

        public DateTime DateSubmitted { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = "Pending";

        public string? AdminRemarks { get; set; }

        public DateTime? ReviewedAt { get; set; }

        // Navigation properties
        public ApplicationUser Applicant { get; set; } = null!;

        public Scholarship Scholarship { get; set; } = null!;

        public ICollection<ApplicationDocument> Documents { get; set; }
            = new List<ApplicationDocument>();
    }
}

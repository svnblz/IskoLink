
using System.ComponentModel.DataAnnotations;

namespace IskoLink.Models
{
    public class ApplicationDocument
    {
        [Key]
        public int DocumentId { get; set; }

        public int ApplicationId { get; set; }

        public int RequirementId { get; set; }

        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public Application Application { get; set; } = null!;

        public ScholarshipRequirement Requirement { get; set; } = null!;
    }
}


using System.ComponentModel.DataAnnotations;

namespace IskoLink.Models
{
    public class ScholarshipRequirement
    {
        [Key]
        public int RequirementId { get; set; }

        public int ScholarshipId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        // Navigation properties
        public Scholarship Scholarship { get; set; } = null!;

        public ICollection<ApplicationDocument> Documents { get; set; }
            = new List<ApplicationDocument>();
    }
}

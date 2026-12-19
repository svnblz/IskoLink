
using System.ComponentModel.DataAnnotations;

namespace IskoLink.Models
{
    public class Scholarship
    {
        public int ScholarshipId { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Benefit { get; set; }

        [Required]
        [MaxLength(50)]
        public string Category { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Provider { get; set; } = string.Empty;

        public DateTime? Deadline { get; set; }

        [Range(1, 1000000)]
        public int? TotalSlots { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? DeletedAtUtc { get; set; }

        [ConcurrencyCheck]
        public bool IsDeleted { get; set; }

        public DateTime DateCreated { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public ICollection<Application> Applications { get; set; }
            = new List<Application>();

        public ICollection<ScholarshipRequirement> Requirements { get; set; }
            = new List<ScholarshipRequirement>();
    }
}

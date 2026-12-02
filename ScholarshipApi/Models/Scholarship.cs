using System.ComponentModel.DataAnnotations;

namespace ScholarshipApi.Models
{
    public class Scholarship : BaseEntity
    {
        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(150)]
        public string Provider { get; set; } = string.Empty;

        [StringLength(50)]
        public string Category { get; set; } = "Academic";

        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(200)]
        public string Benefit { get; set; } = string.Empty;

        /// <summary>Documents the applicant must upload.</summary>
        [StringLength(2000)]
        public string? Requirements { get; set; }

        /// <summary>Highest GWA accepted, or null when there is no GWA requirement.</summary>
        [Range(1.0, 5.0)]
        public decimal? GwaRequirement { get; set; }

        /// <summary>Applications open on this date (null = already open).</summary>
        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; }

        /// <summary>Last day to apply, stored as the end of that day (null = rolling).</summary>
        [DataType(DataType.Date)]
        public DateTime? Deadline { get; set; }

        // ENCAPSULATION: slot counters change only via SetTotalSlots() or the atomic SQL in ScholarshipService.
        public int TotalSlots { get; private set; }
        public int AvailableSlots { get; private set; }

        /// <summary>false = closed. The row is kept so historical applications stay intact (soft delete).</summary>
        public bool IsActive { get; set; } = true;
        public bool IsVerified { get; set; }
        public bool IsFeatured { get; set; }

        [Timestamp]
        public byte[]? RowVersion { get; set; }   // optimistic concurrency token

        public ICollection<ScholarshipApplication> Applications { get; set; } = new List<ScholarshipApplication>();

        public bool IsOpenAt(DateTime now) =>
            IsActive && AvailableSlots > 0
            && (StartDate is null || now >= StartDate)
            && (Deadline is null || now <= Deadline);

        /// <summary>Resize total slots while preserving the number already taken.</summary>
        public void SetTotalSlots(int newTotal)
        {
            if (newTotal < 1) throw new ArgumentOutOfRangeException(nameof(newTotal), "Slots must be at least 1.");
            var taken = TotalSlots - AvailableSlots;
            if (newTotal < taken)
                throw new InvalidOperationException($"{taken} slots are already taken; total cannot go below that.");
            TotalSlots = newTotal;
            AvailableSlots = newTotal - taken;
        }
    }
}

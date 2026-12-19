using System.ComponentModel.DataAnnotations;
using IskoLink.Models;

namespace IskoLink.ViewModels
{
    public class ScholarshipFormViewModel
    {
        public int? ScholarshipId { get; set; }

        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Benefit { get; set; }

        [Required, StringLength(50)]
        public string Category { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Provider { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime? Deadline { get; set; }

        [Range(1, 1000000)]
        public int? TotalSlots { get; set; }

        public bool IsActive { get; set; } = true;

        [Display(Name = "Requirements (one per line)")]
        public string? RequirementsText { get; set; }

        public static ScholarshipFormViewModel FromScholarship(Scholarship s)
        {
            return new ScholarshipFormViewModel
            {
                ScholarshipId = s.ScholarshipId,
                Name = s.Name,
                Description = s.Description,
                Benefit = s.Benefit,
                Category = s.Category,
                Provider = s.Provider,
                Deadline = s.Deadline,
                TotalSlots = s.TotalSlots,
                IsActive = s.IsActive,
                RequirementsText = string.Join(
                    Environment.NewLine,
                    s.Requirements.Select(r => r.Name))
            };
        }

        public Scholarship ToScholarship()
        {
            return new Scholarship
            {
                ScholarshipId = ScholarshipId ?? 0,
                Name = Name.Trim(),
                Description = Description.Trim(),
                Benefit = string.IsNullOrWhiteSpace(Benefit)
                    ? null : Benefit.Trim(),
                Category = Category.Trim(),
                Provider = Provider.Trim(),
                Deadline = Deadline,
                TotalSlots = TotalSlots,
                IsActive = IsActive
            };
        }

        public List<ScholarshipRequirement> ParseRequirements()
        {
            if (string.IsNullOrWhiteSpace(RequirementsText))
                return new List<ScholarshipRequirement>();

            return RequirementsText
                .Split(new[] { "\r\n", "\n" },
                    StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(line => new ScholarshipRequirement
                {
                    Name = line.Length > 100 ? line[..100] : line
                })
                .ToList();
        }
    }
}
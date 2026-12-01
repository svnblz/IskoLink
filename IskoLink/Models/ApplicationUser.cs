
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace IskoLink.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? StudentNumber { get; set; }

        public ICollection<Application> Applications { get; set; }
            = new List<Application>();

    }
}

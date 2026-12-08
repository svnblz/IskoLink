using System.ComponentModel.DataAnnotations;
using IskoLink.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IskoLink.Controllers
{
    [Authorize(Roles = Roles.Applicant)]
    [Route("applicant/account")]
    public class ApplicantAccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        public ApplicantAccountController(UserManager<ApplicationUser> userManager) { _userManager = userManager; }

        public class UpdateProfileRequest
        {
            [Required, MaxLength(100)]
            public string FirstName { get; set; } = string.Empty;
            [Required, MaxLength(100)]
            public string LastName { get; set; } = string.Empty;
            [MaxLength(20)]
            public string? StudentNumber { get; set; }
            [EmailAddress]
            public string? Email { get; set; }
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            return Json(new { user.Id, user.FirstName, user.LastName, user.Email, user.StudentNumber });
        }

        [HttpPost("update")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update([FromForm] UpdateProfileRequest req)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            user.FirstName = req.FirstName.Trim();
            user.LastName = req.LastName.Trim();
            user.StudentNumber = string.IsNullOrWhiteSpace(req.StudentNumber) ? null : req.StudentNumber.Trim();

            if (!string.IsNullOrWhiteSpace(req.Email) && !string.Equals(req.Email, user.Email, StringComparison.OrdinalIgnoreCase))
            {
                var setEmail = await _userManager.SetEmailAsync(user, req.Email.Trim());
                if (!setEmail.Succeeded) return BadRequest(new { errors = setEmail.Errors.Select(e => e.Description) });
                var setUserName = await _userManager.SetUserNameAsync(user, req.Email.Trim());
                if (!setUserName.Succeeded) return BadRequest(new { errors = setUserName.Errors.Select(e => e.Description) });
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
            return Ok(new { message = "Profile updated." });
        }
    }
}

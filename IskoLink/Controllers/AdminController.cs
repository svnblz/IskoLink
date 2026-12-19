using IskoLink.Data;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    [Authorize(Roles = Roles.AdminRoles)]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Workspace(string section = "Students")
        {
            if (section is not ("Students" or "Reports" or "Activity logs" or "Settings" or "Alerts"))
                return NotFound();
            ViewData["Title"] = section;
            var records = _context.Applications.AsNoTracking().Where(a => a.Status != ApplicationStatus.Draft);
            if (section == "Alerts") records = records.Where(a => a.Status == ApplicationStatus.Pending);
            if (section == "Settings")
            {
                ViewBag.Admin = await HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>().GetUserAsync(User);
                return View(new List<Application>());
            }
            if (section is "Reports" or "Alerts")
            {
                ViewBag.Programs = await _context.ListedScholarships.AsNoTracking().OrderBy(s => s.Deadline).ToListAsync();
                records = records.Include(a => a.Documents);
            }
            if (section == "Students")
            {
                var applicants = await HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>()
                    .GetUsersInRoleAsync(Roles.Applicant);
                ViewData["Students"] = applicants;
            }
            return View(await records.Include(a => a.Applicant).Include(a => a.Scholarship)
                .OrderByDescending(a => a.ReviewedAt ?? a.DateSubmitted).ToListAsync());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Settings([FromServices] UserManager<ApplicationUser> userManager,
            [FromServices] SignInManager<ApplicationUser> signIn, string? firstName, string? lastName,
            string? currentPassword, string? newPassword, string? confirmPassword, string task)
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            IdentityResult result;
            if (task == "password")
            {
                if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword) || newPassword != confirmPassword)
                {
                    TempData["Error"] = "Enter your current password and matching new passwords.";
                    return RedirectToAction(nameof(Workspace), new { section = "Settings" });
                }
                result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
                if (result.Succeeded) await signIn.RefreshSignInAsync(user);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) ||
                    firstName.Length > 100 || lastName.Length > 100) return BadRequest();
                await using var transaction = await _context.Database.BeginTransactionAsync();
                if (await AdminNames.TakenAsync(_context, firstName, lastName, user.Id))
                {
                    TempData["Error"] = AdminNames.Duplicate;
                    return RedirectToAction(nameof(Workspace), new { section = "Settings" });
                }
                user.FirstName = AdminNames.Clean(firstName);
                user.LastName = AdminNames.Clean(lastName);
                result = await userManager.UpdateAsync(user);
                if (result.Succeeded) await transaction.CommitAsync();
            }
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Settings updated." :
                string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Workspace), new { section = "Settings" });
        }

        public async Task<IActionResult> Messages() =>
            View(await _context.SupportMessages.OrderByDescending(m => m.Created).ToListAsync());

        public async Task<IActionResult> Index()
        {
            var recent = await _context.Applications.Where(a => a.Status != ApplicationStatus.Draft)
                .Include(a => a.Applicant)
                .Include(a => a.Scholarship)
                .OrderByDescending(a => a.DateSubmitted)
                .Take(6)
                .Select(a => new RecentApplicationItem
                {
                    ApplicationId = a.ApplicationId,
                    ApplicantName = (a.Applicant.FirstName + " " + a.Applicant.LastName).Trim(),
                    ScholarshipName = a.Scholarship.Name,
                    Status = a.Status,
                    DateSubmitted = a.DateSubmitted
                })
                .ToListAsync();

            var programs = await _context.ListedScholarships.Select(s => new DashboardProgram(
                s.ScholarshipId, s.Name, s.Deadline, s.IsActive, s.TotalSlots,
                s.Applications.Count(a => a.Status == ApplicationStatus.Approved),
                s.Applications.Count(a => a.Status != ApplicationStatus.Draft))).ToListAsync();
            var active = programs.Where(s => s.IsActive).ToList();
            var pending = _context.Applications.Where(a => a.Status == ApplicationStatus.Pending);
            var counts = await _context.Applications.Where(a => a.Status != ApplicationStatus.Draft)
                .GroupBy(a => a.Status).Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.Status, g => g.Count);
            var vm = new AdminDashboardViewModel
            {
                Programs = programs.OrderByDescending(s => s.Submissions).ThenBy(s => s.Name).ToList(),
                TotalScholarships = programs.Count,
                ActiveScholarships = active.Count,
                NextDeadline = active.Where(s => s.Deadline >= DateTime.UtcNow).MinBy(s => s.Deadline),
                OpenSlots = active.Sum(s => Math.Max(0L, (long)(s.Slots ?? 0) - s.Approved)),
                OldestPending = await pending.MinAsync(a => (DateTime?)a.DateSubmitted),
                ReturnedDocuments = await pending.CountAsync(a => a.ReviewedAt != null &&
                    a.AdminRemarks != null && a.AdminRemarks != "" && !a.Documents.Any(d => d.UploadedAt > a.ReviewedAt)),
                PendingApplications = counts.GetValueOrDefault(ApplicationStatus.Pending),
                ApprovedApplications = counts.GetValueOrDefault(ApplicationStatus.Approved),
                StatusCounts = counts,
                TotalApplications = counts.Values.Sum(),
                RecentApplications = recent
            };
            return View(vm);
        }
    }
}

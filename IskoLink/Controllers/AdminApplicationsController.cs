using IskoLink.Data;
using IskoLink.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    [Authorize(Roles = Roles.AdminRoles)]
    public class AdminApplicationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminApplicationsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index(string? status, int? scholarshipId)
        {
            var query = _context.Applications.Where(a => a.Status != ApplicationStatus.Draft)
                .Include(a => a.Applicant)
                .Include(a => a.Scholarship)
                .Include(a => a.Documents)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(a => a.Status == status);
            }
            if (scholarshipId.HasValue)
            {
                query = query.Where(a => a.ScholarshipId == scholarshipId.Value);
            }

            ViewBag.Status = status;
            ViewBag.ScholarshipId = scholarshipId;
            ViewBag.Scholarships = await _context.ListedScholarships.OrderBy(s => s.Name).ToListAsync();

            var list = await query.OrderByDescending(a => a.DateSubmitted).ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> Details(int id)
        {
            var application = await _context.Applications.Where(a => a.Status != ApplicationStatus.Draft)
                .Include(a => a.Applicant)
                .Include(a => a.Scholarship)
                .ThenInclude(s => s.Requirements)
                .Include(a => a.Documents)
                .ThenInclude(d => d.Requirement)
                .FirstOrDefaultAsync(a => a.ApplicationId == id);
            if (application == null) return NotFound();
            return View(application);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? adminRemarks)
        {
            var allowed = new[] { "Pending", "Approved", "Rejected" };
            if (!allowed.Contains(status))
            {
                TempData["Error"] = "Invalid status.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var application = await _context.Applications.Where(a => a.Status != ApplicationStatus.Draft)
                .Include(a => a.Scholarship)
                .FirstOrDefaultAsync(a => a.ApplicationId == id);
            if (application == null) return NotFound();

            // Prevent approving beyond available slots (count approved excluding this one).
            if (status == "Approved" && application.Scholarship.TotalSlots.HasValue)
            {
                var approvedCount = await _context.Applications.Where(a => a.Status != ApplicationStatus.Draft)
                    .CountAsync(a => a.ScholarshipId == application.ScholarshipId && a.Status == "Approved" && a.ApplicationId != id);
                if (approvedCount >= application.Scholarship.TotalSlots.Value)
                {
                    TempData["Error"] = "Cannot approve: no available slots remaining for this scholarship.";
                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            var remarks = string.IsNullOrWhiteSpace(adminRemarks) ? null : adminRemarks.Trim();
            var changed = await _context.Applications
                .Where(a => a.ApplicationId == id && a.Status != ApplicationStatus.Cancelled && a.Status != ApplicationStatus.Draft)
                .ExecuteUpdateAsync(q => q.SetProperty(a => a.Status, status)
                    .SetProperty(a => a.AdminRemarks, remarks)
                    .SetProperty(a => a.ReviewedAt, DateTime.UtcNow));
            if (changed == 0)
            {
                TempData["Error"] = "This application is no longer available for review.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Success"] = $"Application marked as {status}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadDocument(int id)
        {
            var doc = await _context.ApplicationDocuments
                .Include(d => d.Application)
                .FirstOrDefaultAsync(d => d.DocumentId == id && d.Application.Status != ApplicationStatus.Draft);
            if (doc == null) return NotFound();

            // FilePath is stored as a relative path like /uploads/...
            var relative = doc.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), relative);
            if (!System.IO.File.Exists(fullPath))
            {
                TempData["Error"] = "File not found on server.";
                return RedirectToAction(nameof(Details), new { id = doc.ApplicationId });
            }

            var contentType = "application/octet-stream";
            return PhysicalFile(fullPath, contentType, doc.FileName);
        }
    }
}

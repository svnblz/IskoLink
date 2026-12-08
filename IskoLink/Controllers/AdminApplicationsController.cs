using IskoLink.Data;
using IskoLink.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    [Authorize(Roles = Roles.Admin)]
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
            var query = _context.Applications
                .Include(a => a.Applicant)
                .Include(a => a.Scholarship)
                .Include(a => a.Documents)
                .Where(a => a.Status != ApplicationStatus.Draft)  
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
            ViewBag.Scholarships = await _context.Scholarships.OrderBy(s => s.Name).ToListAsync();

            var list = await query.OrderByDescending(a => a.DateSubmitted).ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> Details(int id)
        {
            var application = await _context.Applications
                .Include(a => a.Applicant)
                .Include(a => a.Scholarship)
                .ThenInclude(s => s.Requirements)
                .Include(a => a.Documents)
                .ThenInclude(d => d.Requirement)
                .FirstOrDefaultAsync(a => a.ApplicationId == id);

            // a draft isn't submitted yet, so the admin can't open it by typing the id
            if (application == null || application.Status == ApplicationStatus.Draft) return NotFound();
            return View(application);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? adminRemarks)
        {
            // only a decision (Approved / Rejected). "Pending" and "Draft" can't be set from here.
            var allowed = new[] { ApplicationStatus.Approved, ApplicationStatus.Rejected };
            if (!allowed.Contains(status))
            {
                TempData["Error"] = "Invalid status.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var application = await _context.Applications
                .Include(a => a.Scholarship)
                .FirstOrDefaultAsync(a => a.ApplicationId == id);

            // drafts can't be approved or rejected
            if (application == null || application.Status == ApplicationStatus.Draft) return NotFound();

            // Prevent approving beyond available also null for totalSlots lol
            if (status == ApplicationStatus.Approved && application.Scholarship.TotalSlots.HasValue)
            {
                var approvedCount = await _context.Applications
                    .CountAsync(a => a.ScholarshipId == application.ScholarshipId
                                     && a.Status == ApplicationStatus.Approved
                                     && a.ApplicationId != id);
                if (approvedCount >= application.Scholarship.TotalSlots.Value)
                {
                    TempData["Error"] = "Cannot approve: no available slots remaining for this scholarship.";
                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            application.Status = status;
            application.AdminRemarks = string.IsNullOrWhiteSpace(adminRemarks) ? null : adminRemarks.Trim();
            application.ReviewedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Application marked as {status}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadDocument(int id)
        {
            var doc = await _context.ApplicationDocuments
                .Include(d => d.Application)
                .FirstOrDefaultAsync(d => d.DocumentId == id);

            //documents of an unsubmitted draft stay private to the applicant
            if (doc == null || doc.Application.Status == ApplicationStatus.Draft) return NotFound();

            var uploadRoot = Path.Combine(_env.ContentRootPath, "PrivateUploads");
            var relative = doc.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(uploadRoot, relative);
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

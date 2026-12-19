using IskoLink.Data;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    [Authorize(Roles = Roles.Applicant)]
    [Route("applicant/applications")]
    public class ApplicantApplicationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public ApplicantApplicationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // View own submitted applications and statuses
        [HttpGet("")]
        public async Task<IActionResult> Mine()
        {
            var userId = _userManager.GetUserId(User);
            var list = await _context.ApplicantApplications(userId)

                .Include(a => a.Scholarship)
                .OrderByDescending(a => a.DateSubmitted)
                .Select(a => new {
                    a.ApplicationId,
                    a.ScholarshipId,
                    Scholarship = a.Scholarship.Name,
                    a.Status,
                    a.DateSubmitted,
                    a.ReviewedAt,
                    a.AdminRemarks
                })
                .ToListAsync();
            return Json(list);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            var a = await _context.ApplicantApplications(userId)
                .Include(x => x.Scholarship)
                .Include(x => x.Documents).ThenInclude(d => d.Requirement)
                .FirstOrDefaultAsync(x => x.ApplicationId == id);
            if (a == null) return NotFound();
            return Json(new {
                a.ApplicationId, a.ScholarshipId, Scholarship = a.Scholarship.Name,
                a.Status, a.DateSubmitted, a.ReviewedAt, a.AdminRemarks,
                Documents = a.Documents.Select(d => new { d.DocumentId, d.FileName, d.FilePath, Requirement = d.Requirement.Name, d.UploadedAt })
            });
        }

        // Submit an application (simple backend; expects scholarshipId)
        [HttpPost("apply")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply([FromForm] int scholarshipId)
        {
            var userId = _userManager.GetUserId(User)!;
            var applicant = await _userManager.GetUserAsync(User);
            if (applicant == null || !ProfileFields.Complete(applicant))
                return BadRequest(new { error = ProfileFields.CompletionNotice });
            var scholarship = await _context.ListedScholarships.Include(s => s.Applications).FirstOrDefaultAsync(s => s.ScholarshipId == scholarshipId && s.IsActive);
            if (scholarship == null) return NotFound(new { error = "Scholarship not found or inactive." });
            if (!ScholarshipDeadline.IsOpen(scholarship, ScholarshipDeadline.Today))
                return BadRequest(new { error = "Scholarship deadline has passed." });

            var exists = await _context.Applications.AnyAsync(a => a.ApplicantId == userId && a.ScholarshipId == scholarshipId);
            if (exists) return BadRequest(new { error = "You already applied to this scholarship." });

            var application = new Application
            {
                ApplicantId = userId,
                ScholarshipId = scholarshipId,
                Status = "Pending",
                DateSubmitted = DateTime.UtcNow
            };
            _context.Applications.Add(application);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Application submitted.", applicationId = application.ApplicationId });
        }

        // Upload a document for a requirement (multipart form: applicationId, requirementId, file)
        [HttpPost("upload")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload([FromForm] int applicationId, [FromForm] int requirementId, IFormFile file)
        {
            var userId = _userManager.GetUserId(User);
            var app = await _context.ApplicantApplications(userId).Include(a => a.Applicant).Include(a => a.Scholarship).ThenInclude(s => s.Requirements)
                .FirstOrDefaultAsync(a => a.ApplicationId == applicationId);
            if (app == null) return NotFound(new { error = "This application is unavailable. Return to My applications to see active scholarships." });
            if (app.Status != "Pending" && app.Status != ApplicationStatus.Draft) return BadRequest(new { error = "Only drafts and pending applications can be modified." });
            if (!ProfileFields.Complete(app.Applicant))
                return BadRequest(new { error = ProfileFields.CompletionNotice });
            if (!app.Scholarship.Requirements.Any(r => r.RequirementId == requirementId))
                return BadRequest(new { error = "Invalid requirement for this scholarship." });
            if (file == null || file.Length == 0) return BadRequest(new { error = "No file uploaded." });

            var allowed = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext)) return BadRequest(new { error = "File type not allowed." });
            if (file.Length > 5 * 1024 * 1024) return BadRequest(new { error = "Max file size is 5MB." });

            var uploadsDir = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads", "applications", applicationId.ToString());
            Directory.CreateDirectory(uploadsDir);
            var storedName = $"{requirementId}_{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploadsDir, storedName);
            using (var stream = System.IO.File.Create(fullPath))
            {
                await file.CopyToAsync(stream);
            }

            var relativePath = $"/uploads/applications/{applicationId}/{storedName}";
            var existing = await _context.ApplicationDocuments.FirstOrDefaultAsync(d => d.ApplicationId == applicationId && d.RequirementId == requirementId);
            if (existing != null)
            {
                // remove old file
                var oldRelative = existing.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var oldFull = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), oldRelative);
                if (System.IO.File.Exists(oldFull)) System.IO.File.Delete(oldFull);
                existing.FileName = Path.GetFileName(file.FileName);
                existing.FilePath = relativePath;
                existing.UploadedAt = DateTime.UtcNow;
            }
            else
            {
                _context.ApplicationDocuments.Add(new ApplicationDocument
                {
                    ApplicationId = applicationId,
                    RequirementId = requirementId,
                    FileName = Path.GetFileName(file.FileName),
                    FilePath = relativePath,
                    UploadedAt = DateTime.UtcNow
                });
            }
            await _context.SaveChangesAsync();
            return Ok(new { message = "Document uploaded.", filePath = relativePath });
        }

        // View own uploaded document (download)
        [HttpGet("documents/{documentId:int}")]
        public async Task<IActionResult> MyDocument(int documentId)
        {
            var userId = _userManager.GetUserId(User);
            var doc = await _context.ApplicantApplications(userId).SelectMany(a => a.Documents)
                .FirstOrDefaultAsync(d => d.DocumentId == documentId);
            if (doc == null) return NotFound();
            var relative = doc.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), relative);
            if (!System.IO.File.Exists(fullPath)) return NotFound();
            return PhysicalFile(fullPath, "application/octet-stream", doc.FileName);
        }

        // Cancel own pending application (optional)
        [HttpPost("{id:int}/cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);
            var app = await _context.ApplicantApplications(userId).Include(a => a.Documents).FirstOrDefaultAsync(a => a.ApplicationId == id);
            if (app == null) return NotFound();
            if (app.Status != "Pending" && app.Status != ApplicationStatus.Draft) return BadRequest(new { error = "Only drafts and pending applications can be cancelled." });

            // clean up files
            foreach (var doc in app.Documents)
            {
                var relative = doc.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var fullPath = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), relative);
                if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
            }
            _context.ApplicationDocuments.RemoveRange(app.Documents);
            _context.Applications.Remove(app);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Application cancelled." });
        }
    }
}


using IskoLink.Data;
using IskoLink.Models;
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

        private const long MaxFileSize = 5 * 1024 * 1024;

        private static readonly string[] AllowedExtensions =
        {
            ".pdf", ".jpg", ".jpeg", ".png"
        };

        public ApplicantApplicationsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // Gets all applications belonging to the logged-in applicant.
        [HttpGet("mine")]
        public async Task<IActionResult> Mine()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            var applications = await _context.Applications
                .Where(a => a.ApplicantId == user.Id)
                .Include(a => a.Scholarship)
                .OrderByDescending(a => a.DateSubmitted)
                .Select(a => new
                {
                    a.ApplicationId,
                    a.ScholarshipId,
                    ScholarshipName = a.Scholarship.Name,
                    a.Status,
                    a.DateSubmitted,
                    a.ReviewedAt,
                    a.AdminRemarks
                })
                .ToListAsync();

            return Ok(applications);
        }

        // Gets the details of one application owned by the applicant.
        [HttpGet("{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            var application = await _context.Applications
                .Include(a => a.Scholarship)
                .Include(a => a.Documents)
                    .ThenInclude(d => d.Requirement)
                .FirstOrDefaultAsync(a =>
                    a.ApplicationId == id &&
                    a.ApplicantId == user.Id);

            if (application == null)
                return NotFound(new { message = "Application not found." });

            var result = new
            {
                application.ApplicationId,
                application.ScholarshipId,
                ScholarshipName = application.Scholarship.Name,
                application.Status,
                application.DateSubmitted,
                application.ReviewedAt,
                application.AdminRemarks,

                Documents = application.Documents.Select(d => new
                {
                    d.DocumentId,
                    d.FileName,
                    RequirementName = d.Requirement.Name,
                    d.UploadedAt
                })
            };

            return Ok(result);
        }

        // Creates an application for a scholarship.
        [HttpPost("apply")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(int scholarshipId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            var scholarship = await _context.Scholarships
                .FirstOrDefaultAsync(s =>
                    s.ScholarshipId == scholarshipId &&
                    s.IsActive);

            if (scholarship == null)
                return NotFound(new { message = "Scholarship not found or unavailable." });

            if (scholarship.Deadline.HasValue &&
                DateTime.UtcNow.Date > scholarship.Deadline.Value.Date)
            {
                return BadRequest(new { message = "The scholarship deadline has passed." });
            }

            var alreadyApplied = await _context.Applications
                .AnyAsync(a =>
                    a.ApplicantId == user.Id &&
                    a.ScholarshipId == scholarshipId);

            if (alreadyApplied)
            {
                return BadRequest(new
                {
                    message = "You have already applied for this scholarship."
                });
            }

            var application = new Application
            {
                ApplicantId = user.Id,
                ScholarshipId = scholarshipId,
                DateSubmitted = DateTime.UtcNow,
                Status = ApplicationStatus.Pending
            };

            _context.Applications.Add(application);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Application submitted successfully.",
                application.ApplicationId,
                application.Status
            });
        }

        // Uploads or replaces a document for an application.
        [HttpPost("upload")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> Upload(
            int applicationId,
            int requirementId,
            IFormFile file)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Please select a file." });

            if (file.Length > MaxFileSize)
                return BadRequest(new { message = "File size must not exceed 5 MB." });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                return BadRequest(new
                {
                    message = "Only PDF, JPG, JPEG, and PNG files are allowed."
                });
            }

            var application = await _context.Applications
                .Include(a => a.Documents)
                .FirstOrDefaultAsync(a =>
                    a.ApplicationId == applicationId &&
                    a.ApplicantId == user.Id);

            if (application == null)
                return NotFound(new { message = "Application not found." });

            if (application.Status != ApplicationStatus.Pending)
            {
                return BadRequest(new
                {
                    message = "Documents can only be uploaded while the application is pending."
                });
            }

            var requirement = await _context.ScholarshipRequirements
                .FirstOrDefaultAsync(r =>
                    r.RequirementId == requirementId &&
                    r.ScholarshipId == application.ScholarshipId);

            if (requirement == null)
            {
                return BadRequest(new
                {
                    message = "The selected requirement does not belong to this scholarship."
                });
            }

            var relativeDirectory = Path.Combine(
                "applications",
                applicationId.ToString());

            var uploadsDirectory = Path.Combine(
                _env.ContentRootPath,
                "PrivateUploads",
                relativeDirectory);

            Directory.CreateDirectory(uploadsDirectory);

            var storedFileName =
                $"{requirementId}_{Guid.NewGuid():N}{extension}";

            var fullPath = Path.Combine(
                uploadsDirectory,
                storedFileName);

            var relativePath = Path.Combine(
                relativeDirectory,
                storedFileName);

            // Save the uploaded file outside wwwroot.
            await using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var existingDocument = application.Documents
                .FirstOrDefault(d => d.RequirementId == requirementId);

            if (existingDocument != null)
            {
                var oldFilePath = existingDocument.FilePath;

                existingDocument.FileName = Path.GetFileName(file.FileName);
                existingDocument.FilePath = relativePath;
                existingDocument.UploadedAt = DateTime.UtcNow;

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    DeleteFileQuietly(relativePath);
                    throw;
                }

                // Delete the old file only after the database update succeeds.
                DeleteFileQuietly(oldFilePath);
            }
            else
            {
                var document = new ApplicationDocument
                {
                    ApplicationId = applicationId,
                    RequirementId = requirementId,
                    FileName = Path.GetFileName(file.FileName),
                    FilePath = relativePath,
                    UploadedAt = DateTime.UtcNow
                };

                _context.ApplicationDocuments.Add(document);

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    DeleteFileQuietly(relativePath);
                    throw;
                }
            }

            return Ok(new { message = "Document uploaded successfully." });
        }

        // Downloads a document only if it belongs to the logged-in applicant.
        [HttpGet("document/{documentId}")]
        public async Task<IActionResult> MyDocument(int documentId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            var document = await _context.ApplicationDocuments
                .Include(d => d.Application)
                .FirstOrDefaultAsync(d =>
                    d.DocumentId == documentId &&
                    d.Application.ApplicantId == user.Id);

            if (document == null)
                return NotFound(new { message = "Document not found." });

            var fullPath = ToFullPath(document.FilePath);

            if (fullPath == null || !System.IO.File.Exists(fullPath))
                return NotFound(new { message = "File not found." });

            var contentType = Path.GetExtension(document.FileName).ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                _ => "application/octet-stream"
            };

            return PhysicalFile(
                fullPath,
                contentType,
                document.FileName);
        }

        // Cancels an application while retaining its history.
        [HttpPost("cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int applicationId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            var application = await _context.Applications
                .FirstOrDefaultAsync(a =>
                    a.ApplicationId == applicationId &&
                    a.ApplicantId == user.Id);

            if (application == null)
                return NotFound(new { message = "Application not found." });

            if (application.Status != ApplicationStatus.Draft &&
                application.Status != ApplicationStatus.Pending)
            {
                return BadRequest(new
                {
                    message = "This application can no longer be cancelled."
                });
            }

            application.Status = ApplicationStatus.Cancelled;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Application cancelled successfully." });
        }

        // Converts a stored relative path into a safe full path.
        private string? ToFullPath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return null;

            var uploadsRoot = Path.GetFullPath(
                Path.Combine(_env.ContentRootPath, "PrivateUploads"));

            var fullPath = Path.GetFullPath(
                Path.Combine(uploadsRoot, relativePath));

            var prefix = uploadsRoot + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return null;

            return fullPath;
        }

        // Deletes a stored file without interrupting the main operation.
        private void DeleteFileQuietly(string relativePath)
        {
            try
            {
                var fullPath = ToFullPath(relativePath);

                if (fullPath != null && System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            catch (IOException)
            {
                // File cleanup can be retried later.
            }
            catch (UnauthorizedAccessException)
            {

            }
        }
    }
}

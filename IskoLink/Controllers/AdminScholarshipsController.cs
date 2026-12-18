using IskoLink.Data;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    [Authorize(Roles = Roles.AdminRoles)]
    public class AdminScholarshipsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminScholarshipsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var list = await _context.ListedScholarships
                .Include(s => s.Requirements)
                .Include(s => s.Applications)
                .OrderByDescending(s => s.DateCreated)
                .ToListAsync();

            return View(list);
        }

        public IActionResult Create()
        {
            return View(new ScholarshipFormViewModel { IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ScholarshipFormViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var scholarship = model.ToScholarship();
            scholarship.DateCreated = DateTime.UtcNow;
            scholarship.Requirements = model.ParseRequirements();

            _context.Scholarships.Add(scholarship);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Scholarship created.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var scholarship = await _context.ListedScholarships
                .Include(s => s.Requirements)
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null) return NotFound();

            return View(ScholarshipFormViewModel.FromScholarship(scholarship));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ScholarshipFormViewModel model)
        {
            if (id != model.ScholarshipId) return BadRequest();
            if (!ModelState.IsValid) return View(model);

            var scholarship = await _context.ListedScholarships
                .Include(s => s.Requirements)
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null) return NotFound();

            scholarship.Name = model.Name.Trim();
            scholarship.Description = model.Description.Trim();
            scholarship.Benefit = string.IsNullOrWhiteSpace(model.Benefit)
                ? null : model.Benefit.Trim();
            scholarship.Category = model.Category.Trim();
            scholarship.Provider = model.Provider.Trim();
            scholarship.Deadline = model.Deadline;
            scholarship.TotalSlots = model.TotalSlots;
            scholarship.IsActive = model.IsActive;

            var desired = model.ParseRequirements();
            var existing = scholarship.Requirements.ToList();

            var referencedIds = await _context.ApplicationDocuments
                .Where(d => d.Requirement.ScholarshipId == id)
                .Select(d => d.RequirementId)
                .Distinct()
                .ToListAsync();

            foreach (var req in existing)
            {
                if (referencedIds.Contains(req.RequirementId)) continue;

                if (!desired.Any(d =>
                    d.Name.Equals(req.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    _context.ScholarshipRequirements.Remove(req);
                }
            }

            foreach (var d in desired)
            {
                if (existing.Any(e =>
                    e.Name.Equals(d.Name, StringComparison.OrdinalIgnoreCase)))
                    continue;

                scholarship.Requirements.Add(new ScholarshipRequirement
                {
                    Name = d.Name,
                    ScholarshipId = id
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Scholarship updated.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var scholarship = await _context.ListedScholarships
                .Include(s => s.Requirements)
                .Include(s => s.Applications)
                .ThenInclude(a => a.Applicant)
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null) return NotFound();

            return View(scholarship);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var scholarship = await _context.ListedScholarships
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null) return NotFound();

            scholarship.IsActive = !scholarship.IsActive;
            await _context.SaveChangesAsync();

            TempData["Success"] = scholarship.IsActive
                ? "Scholarship reactivated."
                : "Scholarship deactivated/closed.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {
            var rows = await _context.Scholarships.AsNoTracking()
                .Where(s => s.IsDeleted)
                .OrderByDescending(s => s.DeletedAtUtc)
                .ThenByDescending(s => s.ScholarshipId)
                .Select(s => new DeletedScholarshipRow(
                    s.Name,
                    s.Provider,
                    s.Deadline,
                    s.Requirements.Count,
                    s.Applications.Count(a => a.Status == ApplicationStatus.Draft),
                    s.Applications.Count(a => a.Status != ApplicationStatus.Draft),
                    s.DeletedAtUtc))
                .ToListAsync();

            return View(rows);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var scholarship = await _context.ListedScholarships
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null) return NotFound();

            return View(scholarship);
        }

        [HttpPost, ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var removed = await _context.ListedScholarships
                .Where(s => s.ScholarshipId == id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(s => s.IsActive, false)
                    .SetProperty(s => s.IsDeleted, true)
                    .SetProperty(s => s.DeletedAtUtc, DateTime.UtcNow));

            TempData["Success"] = removed > 0
                ? "Scholarship moved to Deleted scholarships."
                : "This scholarship has already been removed.";

            return RedirectToAction(nameof(Index));
        }
    }
}
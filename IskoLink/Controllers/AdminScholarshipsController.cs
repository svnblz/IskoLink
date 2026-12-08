using IskoLink.Data;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminScholarshipsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminScholarshipsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var list = await _context.Scholarships
                .Include(s => s.Requirements)
                // drafts aren't submitted yet, so admins don't see them in counts
                .Include(s => s.Applications.Where(a => a.Status != ApplicationStatus.Draft))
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
            if (!ModelState.IsValid)
                return View(model);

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
            var scholarship = await _context.Scholarships
                .Include(s => s.Requirements)
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null)
                return NotFound();

            return View(ScholarshipFormViewModel.FromScholarship(scholarship));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ScholarshipFormViewModel model)
        {
            if (id != model.ScholarshipId)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var scholarship = await _context.Scholarships
                .Include(s => s.Requirements)
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null)
                return NotFound();

            scholarship.Name = model.Name.Trim();
            scholarship.Description = model.Description.Trim();
            scholarship.Benefit = string.IsNullOrWhiteSpace(model.Benefit)
                ? null
                : model.Benefit.Trim();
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

            var kept = new List<string>();

            foreach (var req in existing)
            {
                if (referencedIds.Contains(req.RequirementId))
                {
                    if (!desired.Any(d =>
                        d.Name.Equals(req.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        kept.Add(req.Name);
                    }
                    continue;
                }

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
                {
                    continue;
                }

                scholarship.Requirements.Add(
                    new ScholarshipRequirement
                    {
                        Name = d.Name,
                        ScholarshipId = id
                    });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Scholarship updated.";

            // explains why a removed requirement is still there
            if (kept.Any())
            {
                TempData["Error"] =
                    "Couldn't remove (applicants already uploaded files): " +
                    string.Join(", ", kept);
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var scholarship = await _context.Scholarships
                .Include(s => s.Requirements)
                // hide drafts 
                .Include(s => s.Applications.Where(a => a.Status != ApplicationStatus.Draft))
                    .ThenInclude(a => a.Applicant)
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null)
                return NotFound();

            return View(scholarship);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var scholarship = await _context.Scholarships.FindAsync(id);

            if (scholarship == null)
                return NotFound();

            scholarship.IsActive = !scholarship.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = scholarship.IsActive
                ? "Scholarship reactivated."
                : "Scholarship deactivated/closed.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
          
            var scholarship = await _context.Scholarships
                .Include(s => s.Applications)
                .Include(s => s.Requirements)
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);

            if (scholarship == null)
                return NotFound();

            if (scholarship.Applications.Any())
            {
                TempData["Error"] =
                    "This scholarship can't be deleted because it already has applications " +
                    "(including unsubmitted drafts). Deactivate it instead.";

                return RedirectToAction(nameof(Index));
            }

            _context.ScholarshipRequirements.RemoveRange(
                scholarship.Requirements);

            _context.Scholarships.Remove(scholarship);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // if a student started a draft between the check above and this save
                TempData["Error"] =
                    "This scholarship can't be deleted because it now has applications. Deactivate it instead.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Scholarship deleted.";

            return RedirectToAction(nameof(Index));
        }
    }
}

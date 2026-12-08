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
            var scholarship = await _context.Scholarships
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

            var scholarship = await _context.Scholarships
                .Include(s => s.Requirements)
                .FirstOrDefaultAsync(s => s.ScholarshipId == id);
            if (scholarship == null) return NotFound();

            scholarship.Name = model.Name.Trim();
            scholarship.Description = model.Description.Trim();
            scholarship.Benefit = string.IsNullOrWhiteSpace(model.Benefit) ? null : model.Benefit.Trim();
            scholarship.Category = model.Category.Trim();
            scholarship.Provider = model.Provider.Trim();
            scholarship.Deadline = model.Deadline;
            scholarship.TotalSlots = model.TotalSlots;
            scholarship.IsActive = model.IsActive;

            // Replace requirements (only those without uploaded documents). Keep ones referenced by documents.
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
                if (!desired.Any(d => d.Name.Equals(req.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    _context.ScholarshipRequirements.Remove(req);
                }
            }

            foreach (var d in desired)
            {
                if (existing.Any(e => e.Name.Equals(d.Name, StringComparison.OrdinalIgnoreCase))) continue;
                scholarship.Requirements.Add(new ScholarshipRequirement { Name = d.Name, ScholarshipId = id });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Scholarship updated.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var scholarship = await _context.Scholarships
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
            var scholarship = await _context.Scholarships.FindAsync(id);
            if (scholarship == null) return NotFound();
            scholarship.IsActive = !scholarship.IsActive;
            await _context.SaveChangesAsync();
            TempData["Success"] = scholarship.IsActive ? "Scholarship reactivated." : "Scholarship deactivated/closed.";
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
            if (scholarship == null) return NotFound();

            if (scholarship.Applications.Any())
            {
                scholarship.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["Error"] = "Scholarship has applications and cannot be deleted. It was deactivated instead.";
                return RedirectToAction(nameof(Index));
            }

            _context.ScholarshipRequirements.RemoveRange(scholarship.Requirements);
            _context.Scholarships.Remove(scholarship);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Scholarship deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}

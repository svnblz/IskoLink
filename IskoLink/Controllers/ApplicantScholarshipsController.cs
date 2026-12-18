using IskoLink.Data;
using IskoLink.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    [Authorize(Roles = Roles.Applicant)]
    [Route("applicant/scholarships")]
    public class ApplicantScholarshipsController : Controller
    {
        private readonly ApplicationDbContext _context;
        public ApplicantScholarshipsController(ApplicationDbContext context) { _context = context; }

        // Browse active scholarships (JSON API)
        [HttpGet("")]
        public async Task<IActionResult> Active()
        {
            var today = ScholarshipDeadline.Today;
            var list = await _context.ListedScholarships
                .Where(s => s.IsActive && (s.Deadline == null || s.Deadline >= today))
                .OrderBy(s => s.Deadline)
                .Select(s => new {
                    s.ScholarshipId, s.Name, s.Description, s.Benefit, s.Category, s.Provider,
                    s.Deadline, s.TotalSlots,
                    Requirements = s.Requirements.Select(r => new { r.RequirementId, r.Name, r.Description })
                })
                .ToListAsync();
            return Json(list);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var s = await _context.ListedScholarships
                .Include(x => x.Requirements)
                .FirstOrDefaultAsync(x => x.ScholarshipId == id && x.IsActive);
            if (s == null) return NotFound();
            return Json(new {
                s.ScholarshipId, s.Name, s.Description, s.Benefit, s.Category, s.Provider, s.Deadline, s.TotalSlots,
                Requirements = s.Requirements.Select(r => new { r.RequirementId, r.Name, r.Description })
            });
        }
    }
}

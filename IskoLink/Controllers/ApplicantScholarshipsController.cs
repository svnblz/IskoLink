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

        // Browse active scholarships (backend endpoint, no applicant UI)
        [HttpGet("")]
        public async Task<IActionResult> Active()
        {
            var now = DateTime.UtcNow;
            var list = await _context.Scholarships
                .Where(s => s.IsActive && (s.Deadline == null || s.Deadline >= now))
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
            var s = await _context.Scholarships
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

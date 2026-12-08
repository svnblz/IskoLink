using IskoLink.Data;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var recent = await _context.Applications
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

            var vm = new AdminDashboardViewModel
            {
                TotalScholarships = await _context.Scholarships.CountAsync(),
                ActiveScholarships = await _context.Scholarships.CountAsync(s => s.IsActive),
                PendingApplications = await _context.Applications.CountAsync(a => a.Status == "Pending"),
                ApprovedApplications = await _context.Applications.CountAsync(a => a.Status == "Approved"),
                RejectedApplications = await _context.Applications.CountAsync(a => a.Status == "Rejected"),
                TotalSlots = await _context.Scholarships.Where(s => s.IsActive && s.TotalSlots != null).SumAsync(s => s.TotalSlots) ?? 0,
                TotalApplications = await _context.Applications.CountAsync(),
                RecentApplications = recent
            };
            return View(vm);
        }
    }
}

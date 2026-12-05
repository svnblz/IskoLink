using IskoLink.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IskoLink.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Dashboard()
    {
        var applicants = await _userManager.GetUsersInRoleAsync("Applicant");

        ViewBag.ApplicantCount = applicants.Count;
        ViewBag.Recent = applicants
            .OrderBy(u => u.Email)
            .Take(5)
            .Select(u => u.Email ?? u.UserName ?? "")
            .ToList();

        return View();
    }

    // Applicants list, with optional search from the top bar (?q=...)
    public async Task<IActionResult> Applicants(string? q)
    {
        var applicants = await _userManager.GetUsersInRoleAsync("Applicant");

        var list = applicants
            .Where(u => string.IsNullOrWhiteSpace(q) ||
                        (u.Email ?? "").Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(u => u.Email)
            .ToList();

        ViewData["Query"] = q;
        return View(list);
    }
}

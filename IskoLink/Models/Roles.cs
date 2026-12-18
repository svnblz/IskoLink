using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace IskoLink.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string LegacyAdmin = "Administrator";
    public const string AdminRoles = Admin + "," + LegacyAdmin;

    public static bool IsAdmin(this ClaimsPrincipal user) =>
        user.IsInRole(Admin) || user.IsInRole(LegacyAdmin);

    public static async Task<bool> IsAdminAsync(this UserManager<ApplicationUser> users, ApplicationUser user) =>
        await users.IsInRoleAsync(user, Admin) || await users.IsInRoleAsync(user, LegacyAdmin);

    public const string Applicant = "Applicant";
}

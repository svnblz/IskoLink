using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace IskoLink.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string LegacyAdmin = "Administrator";
    public const string AdminRoles = Admin + "," + LegacyAdmin;

    public static bool IsAdmin(this ClaimsPrincipal user) =>
        user.IsInRole(Admin) || user.IsInRole(LegacyAdmin);

    public static async Task<bool> IsAdminAsync(
        this UserManager<ApplicationUser> users,
        ApplicationUser user) =>
        await users.IsInRoleAsync(user, Admin) ||
        await users.IsInRoleAsync(user, LegacyAdmin);

    // Only a browser on the development machine may register without an existing admin.
    public static bool CanRegisterLocalAdmin(this HttpContext context) =>
        context.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment()
        && context.Connection.RemoteIpAddress is { } address
        && System.Net.IPAddress.IsLoopback(address)
        && context.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";

    public const string Applicant = "Applicant";
}
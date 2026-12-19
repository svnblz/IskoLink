using IskoLink.Models;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Data;

internal static class AdminNames
{
    public const string Duplicate = "An administrator already uses this full name.";

    public static string Clean(string name) =>
        string.Join(" ", name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // Hold the lock through the caller's transaction so two simultaneous requests
    // cannot both reserve the same name before the admin role has been assigned.
    public static async Task<bool> TakenAsync(ApplicationDbContext db, string first, string last, string? exceptId = null)
    {
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = 'IskoLink.AdminNames',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 50001, 'Unable to lock administrator names.', 1;
            """);
        var names = await (from user in db.Users
                           join membership in db.UserRoles on user.Id equals membership.UserId
                           join role in db.Roles on membership.RoleId equals role.Id
                           where user.Id != exceptId && (role.Name == Roles.Admin || role.Name == Roles.LegacyAdmin)
                           select new { user.FirstName, user.LastName }).ToListAsync();
        var fullName = Clean(first + " " + last);
        return names.Any(n => string.Equals(Clean(n.FirstName + " " + n.LastName),
            fullName, StringComparison.OrdinalIgnoreCase));
    }
}

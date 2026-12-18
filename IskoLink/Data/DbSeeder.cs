using IskoLink.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.MigrateAsync();

            if (!await roleManager.RoleExistsAsync(Roles.Admin))
                await roleManager.CreateAsync(new IdentityRole(Roles.Admin));

            if (!await roleManager.RoleExistsAsync(Roles.LegacyAdmin))
                await roleManager.CreateAsync(new IdentityRole(Roles.LegacyAdmin));

            if (!await roleManager.RoleExistsAsync(Roles.Applicant))
                await roleManager.CreateAsync(new IdentityRole(Roles.Applicant));
        }
    }
}
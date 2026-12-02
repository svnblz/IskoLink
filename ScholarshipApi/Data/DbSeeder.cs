namespace ScholarshipApi.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var config = sp.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        foreach (var role in new[] { AppRoles.Admin, AppRoles.Applicant })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));

        // Admin comes from configuration (appsettings.Development.json / user-secrets), never from code.
        var email = config["SeedAdmin:Email"];
        var password = config["SeedAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password)
            && await users.FindByEmailAsync(email) is null)
        {
            var admin = new ApplicationUser { UserName = email, Email = email, FullName = "System Administrator", EmailConfirmed = true };
            var result = await users.CreateAsync(admin, password);
            if (result.Succeeded) await users.AddToRoleAsync(admin, AppRoles.Admin);
        }

        if (!await db.Scholarships.AnyAsync())
        {
            var samples = new[]
            {
                ("Academic Excellence Grant", "University Scholarship Office", "Academic", "Tuition discount and book allowance", (decimal?)1.75m, 30),
                ("STEM Future Leaders", "Department of Science", "STEM", "Monthly stipend of PHP 7,000", (decimal?)2.00m, 20),
                ("Community Service Award", "Student Affairs", "Service", "One-time grant of PHP 15,000", (decimal?)null, 15)
            };
            foreach (var (name, provider, category, benefit, gwa, slots) in samples)
            {
                var s = new Scholarship
                {
                    Name = name, Provider = provider, Category = category, Benefit = benefit, GwaRequirement = gwa,
                    Description = $"{name} offered by {provider}.",
                    Requirements = "Certificate of enrollment, grade report, valid school ID",
                    StartDate = DateTime.Today,
                    Deadline = DateTime.Today.AddDays(60).AddDays(1).AddTicks(-1),
                    IsVerified = true
                };
                s.SetTotalSlots(slots);
                db.Scholarships.Add(s);
            }
            await db.SaveChangesAsync();
        }
    }
}

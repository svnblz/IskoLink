namespace ScholarshipApi.Services;

public class AccountCleanupService : IAccountCleanupService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IScholarshipService _scholarships;
    private readonly IFileStorageService _storage;

    public AccountCleanupService(ApplicationDbContext db, UserManager<ApplicationUser> users,
        IScholarshipService scholarships, IFileStorageService storage)
    {
        _db = db; _users = users; _scholarships = scholarships; _storage = storage;
    }

    /// <summary>Accounts sharing the same normalised email or student ID.</summary>
    public async Task<List<DuplicateGroup>> FindDuplicatesAsync()
    {
        var all = await _db.Users.AsNoTracking().ToListAsync();
        var byEmail = all.Where(u => u.Email != null)
            .GroupBy(u => NormaliseEmail(u.Email!))
            .Where(g => g.Count() > 1)
            .Select(g => new DuplicateGroup($"Email: {g.Key}", g.OrderBy(u => u.CreatedAt).ToList()));
        var byStudentId = all.Where(u => !string.IsNullOrWhiteSpace(u.StudentIdNumber))
            .GroupBy(u => u.StudentIdNumber!.Trim())
            .Where(g => g.Count() > 1)
            .Select(g => new DuplicateGroup($"Student ID: {g.Key}", g.OrderBy(u => u.CreatedAt).ToList()));
        return byEmail.Concat(byStudentId).ToList();
    }

    public async Task<ServiceResult> DeleteAccountAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null) return ServiceResult.Fail("Account not found.");
        if (await _users.IsInRoleAsync(user, AppRoles.Admin)) return ServiceResult.Fail("Admin accounts cannot be removed here.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        // give back slots held by undecided applications
        var openScholarshipIds = await _db.Applications
            .Where(a => a.ApplicantId == userId && (a.Status == ApplicationStatus.Pending || a.Status == ApplicationStatus.UnderReview))
            .Select(a => a.ScholarshipId).ToListAsync();
        foreach (var sid in openScholarshipIds) await _scholarships.ReleaseSlotAsync(sid);

        var result = await _users.DeleteAsync(user);   // cascades to applications + document rows
        if (!result.Succeeded) return ServiceResult.Fail(string.Join("; ", result.Errors.Select(e => e.Description)));
        await tx.CommitAsync();

        _storage.DeleteAllForUser(userId);             // remove files after the DB commit succeeds
        return ServiceResult.Ok();
    }

    /// <summary>Deletes unverified (never confirmed) or inactive (no login) applicant accounts older than N days.
    /// Applicants with an Approved scholarship are kept as historical records.</summary>
    public async Task<int> PurgeStagnantAsync(int days)
    {
        var cutoff = DateTime.UtcNow.AddDays(-days);
        var ids = await (from u in _db.Users
                         join ur in _db.UserRoles on u.Id equals ur.UserId
                         join r in _db.Roles on ur.RoleId equals r.Id
                         where r.Name == AppRoles.Applicant
                               && ((!u.EmailConfirmed && u.CreatedAt < cutoff)
                                   || (u.EmailConfirmed && (u.LastLoginAt ?? u.CreatedAt) < cutoff))
                               && !_db.Applications.Any(a => a.ApplicantId == u.Id && a.Status == ApplicationStatus.Approved)
                         select u.Id).ToListAsync();

        var purged = 0;
        foreach (var id in ids)
            if ((await DeleteAccountAsync(id)).Succeeded) purged++;
        return purged;
    }

    private static string NormaliseEmail(string email)
    {
        var parts = email.Trim().ToLowerInvariant().Split('@');
        return parts.Length == 2 ? $"{parts[0].Split('+')[0]}@{parts[1]}" : email.ToLowerInvariant();
    }
}

namespace ScholarshipApi.Services;

public class ApplicationService : IApplicationService
{
    private readonly ApplicationDbContext _db;
    private readonly IScholarshipService _scholarships;
    private readonly IFileStorageService _storage;

    public ApplicationService(ApplicationDbContext db, IScholarshipService scholarships, IFileStorageService storage)
    {
        _db = db; _scholarships = scholarships; _storage = storage;
    }

    public async Task<ServiceResult> SubmitAsync(string applicantId, int scholarshipId, IEnumerable<IFormFile> files)
    {
        var fileList = files.ToList();
        if (fileList.Count == 0) return ServiceResult.Fail("Upload at least one document.");
        foreach (var f in fileList)
            if (_storage.Validate(f) is { } error) return ServiceResult.Fail(error);

        if (await _db.Applications.AnyAsync(a => a.ScholarshipId == scholarshipId && a.ApplicantId == applicantId))
            return ServiceResult.Fail("You already applied to this scholarship.");

        // 1) atomically take a slot (fails if full, closed, or outside the date window)
        if (!await _scholarships.TryReserveSlotAsync(scholarshipId))
            return ServiceResult.Fail("This scholarship is closed or has no slots left.");

        var saved = new List<string>();
        try
        {
            var app = new ScholarshipApplication { ScholarshipId = scholarshipId, ApplicantId = applicantId };
            foreach (var f in fileList)
            {
                var doc = await _storage.SaveAsync(f, applicantId);
                saved.Add(doc.StoredFileName);
                app.Documents.Add(doc);
            }
            _db.Applications.Add(app);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            // compensate: remove files and give the slot back
            foreach (var name in saved) _storage.Delete(applicantId, name);
            await _scholarships.ReleaseSlotAsync(scholarshipId);
            if (ex is DbUpdateException) return ServiceResult.Fail("You already applied to this scholarship.");
            throw;
        }
    }

    public Task<List<ScholarshipApplication>> GetForApplicantAsync(string applicantId) =>
        _db.Applications.AsNoTracking()
            .Include(a => a.Scholarship).Include(a => a.Documents)
            .Where(a => a.ApplicantId == applicantId)
            .OrderByDescending(a => a.CreatedAt).ToListAsync();

    public Task<ScholarshipApplication?> GetAsync(int id) =>
        _db.Applications.Include(a => a.Scholarship).Include(a => a.Applicant).Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<List<ScholarshipApplication>> SearchAsync(ApplicationFilter f)
    {
        var q = _db.Applications.AsNoTracking().Include(a => a.Scholarship).Include(a => a.Applicant).Include(a => a.Documents).AsQueryable();
        if (f.Status.HasValue) q = q.Where(a => a.Status == f.Status);
        if (f.ScholarshipId.HasValue) q = q.Where(a => a.ScholarshipId == f.ScholarshipId);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var term = f.Search.Trim();
            q = q.Where(a => a.Applicant!.FullName.Contains(term)
                          || a.Applicant.Email!.Contains(term)
                          || a.Applicant.StudentIdNumber!.Contains(term));
        }
        return await q.OrderByDescending(a => a.CreatedAt).ToListAsync();
    }

    public async Task<ServiceResult> UpdateStatusAsync(int id, ApplicationStatus newStatus, string? notes, string reviewerId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        var app = await _db.Applications.FindAsync(id);
        if (app is null) return ServiceResult.Fail("Application not found.");
        if (app.Status is ApplicationStatus.Approved or ApplicationStatus.Rejected)
            return ServiceResult.Fail("This application has already been decided.");
        if (newStatus == ApplicationStatus.Pending || newStatus == app.Status)
            return ServiceResult.Fail("Invalid status change.");

        app.Status = newStatus;
        app.ReviewerNotes = notes;
        app.ReviewedAt = DateTime.UtcNow;
        app.ReviewedById = reviewerId;

        try
        {
            await _db.SaveChangesAsync();
            if (newStatus == ApplicationStatus.Rejected)
                await _scholarships.ReleaseSlotAsync(app.ScholarshipId);   // rejected applicants free their slot
            await tx.CommitAsync();
            return ServiceResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("Another reviewer just updated this application. Reload and try again.");
        }
    }

    public async Task<Dictionary<ApplicationStatus, int>> CountByStatusAsync()
    {
        var counts = await _db.Applications.GroupBy(a => a.Status)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        return Enum.GetValues<ApplicationStatus>()
            .ToDictionary(s => s, s => counts.FirstOrDefault(c => c.Key == s)?.Count ?? 0);
    }
}

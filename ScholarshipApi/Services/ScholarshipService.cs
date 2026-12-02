using System.Linq.Expressions;

namespace ScholarshipApi.Services;

public class ScholarshipService : IScholarshipService
{
    private readonly ApplicationDbContext _db;
    public ScholarshipService(ApplicationDbContext db) => _db = db;   // DIP: dependency injected, not created here

    public Task<List<Scholarship>> GetOpenAsync() =>
        _db.Scholarships.AsNoTracking().Where(OpenAt(DateTime.Now))
            .OrderBy(s => s.Deadline == null).ThenBy(s => s.Deadline).ToListAsync();

    public Task<List<Scholarship>> GetAllAsync() =>
        _db.Scholarships.AsNoTracking().OrderByDescending(s => s.CreatedAt).ToListAsync();

    public Task<Scholarship?> GetAsync(int id) => _db.Scholarships.FirstOrDefaultAsync(s => s.Id == id);

    public async Task<Scholarship> CreateAsync(ScholarshipRequest vm)
    {
        var s = new Scholarship();
        Map(vm, s);
        s.SetTotalSlots(vm.TotalSlots);
        _db.Scholarships.Add(s);
        await _db.SaveChangesAsync();
        return s;
    }

    public async Task<ServiceResult> UpdateAsync(ScholarshipRequest vm)
    {
        var s = await _db.Scholarships.FindAsync(vm.Id);
        if (s is null) return ServiceResult.Fail("Scholarship not found.");
        try
        {
            Map(vm, s);
            s.SetTotalSlots(vm.TotalSlots);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }
        catch (InvalidOperationException ex) { return ServiceResult.Fail(ex.Message); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("Someone else changed this scholarship. Reload and try again."); }
    }

    /// <summary>"Delete" = close. The row and its applications stay for historical records.</summary>
    public async Task<ServiceResult> SetActiveAsync(int id, bool isActive)
    {
        var rows = await _db.Scholarships.Where(s => s.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, isActive));
        return rows == 1 ? ServiceResult.Ok() : ServiceResult.Fail("Scholarship not found.");
    }

    /// <summary>
    /// RACE-CONDITION SAFE: a single conditional UPDATE. The database decrements only if a slot is still
    /// free, so two simultaneous applicants can never take the last slot twice.
    /// </summary>
    public async Task<bool> TryReserveSlotAsync(int scholarshipId)
    {
        var rows = await _db.Scholarships
            .Where(s => s.Id == scholarshipId).Where(OpenAt(DateTime.Now))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AvailableSlots, x => x.AvailableSlots - 1));
        return rows == 1;
    }

    public Task ReleaseSlotAsync(int scholarshipId) =>
        _db.Scholarships.Where(s => s.Id == scholarshipId && s.AvailableSlots < s.TotalSlots)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AvailableSlots, x => x.AvailableSlots + 1));

    /// <summary>Open = active, has a free slot, and today is inside the start/deadline window (server local time).</summary>
    private static Expression<Func<Scholarship, bool>> OpenAt(DateTime now) =>
        s => s.IsActive && s.AvailableSlots > 0
             && (s.StartDate == null || s.StartDate <= now)
             && (s.Deadline == null || s.Deadline >= now);

    private static void Map(ScholarshipRequest vm, Scholarship s)
    {
        s.Name = vm.Name.Trim();
        s.Provider = vm.Provider.Trim();
        s.Category = vm.Category.Trim();
        s.Description = vm.Description.Trim();
        s.Benefit = vm.Benefit.Trim();
        s.Requirements = vm.Requirements?.Trim();
        s.GwaRequirement = vm.GwaRequirement;
        s.StartDate = vm.StartDate?.Date;
        s.Deadline = vm.Deadline?.Date.AddDays(1).AddTicks(-1);   // deadline = end of that day
        s.IsVerified = vm.IsVerified;
        s.IsFeatured = vm.IsFeatured;
    }
}

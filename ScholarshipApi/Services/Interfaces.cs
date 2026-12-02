namespace ScholarshipApi.Services;

// ABSTRACTION: controllers depend on these contracts, never on concrete classes (DIP).
// Each interface is small and focused (ISP).

public interface IFileStorageService
{
    string? Validate(IFormFile file);                                   // null = OK, otherwise error message
    Task<ApplicationDocument> SaveAsync(IFormFile file, string ownerId);
    string GetPhysicalPath(string ownerId, string storedFileName);
    void Delete(string ownerId, string storedFileName);
    void DeleteAllForUser(string ownerId);
}

public interface IScholarshipService
{
    Task<List<Scholarship>> GetOpenAsync();
    Task<List<Scholarship>> GetAllAsync();
    Task<Scholarship?> GetAsync(int id);
    Task<Scholarship> CreateAsync(ScholarshipRequest vm);
    Task<ServiceResult> UpdateAsync(ScholarshipRequest vm);
    Task<ServiceResult> SetActiveAsync(int id, bool isActive);
    Task<bool> TryReserveSlotAsync(int scholarshipId);   // atomic, race-condition safe
    Task ReleaseSlotAsync(int scholarshipId);
}

public interface IApplicationService
{
    Task<ServiceResult> SubmitAsync(string applicantId, int scholarshipId, IEnumerable<IFormFile> files);
    Task<List<ScholarshipApplication>> GetForApplicantAsync(string applicantId);
    Task<ScholarshipApplication?> GetAsync(int id);
    Task<List<ScholarshipApplication>> SearchAsync(ApplicationFilter filter);
    Task<ServiceResult> UpdateStatusAsync(int id, ApplicationStatus newStatus, string? notes, string reviewerId);
    Task<Dictionary<ApplicationStatus, int>> CountByStatusAsync();
}

public record DuplicateGroup(string Key, List<ApplicationUser> Users);

public interface IAccountCleanupService
{
    Task<List<DuplicateGroup>> FindDuplicatesAsync();
    Task<ServiceResult> DeleteAccountAsync(string userId);       // removes user + applications + files
    Task<int> PurgeStagnantAsync(int days);
}

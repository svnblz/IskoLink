namespace ScholarshipApi.Dtos;

public record ScholarshipDto(int Id, string Name, string Provider, string Category, string Description, string Benefit,
    string? Requirements, decimal? GwaRequirement, DateTime? StartDate, DateTime? Deadline,
    int TotalSlots, int AvailableSlots, bool IsActive, bool IsVerified, bool IsFeatured, bool IsOpen);

public record DocumentDto(int Id, string FileName, string ContentType, long SizeBytes, string DownloadUrl);

public record ApplicationDto(int Id, int ScholarshipId, string? ScholarshipName, ApplicationStatus Status,
    string? ReviewerNotes, DateTime SubmittedAt, DateTime? ReviewedAt, List<DocumentDto> Documents);

public record AdminApplicationDto(int Id, int ScholarshipId, string? ScholarshipName,
    string ApplicantId, string? ApplicantName, string? ApplicantEmail, string? StudentIdNumber,
    ApplicationStatus Status, string? ReviewerNotes, DateTime SubmittedAt, DateTime? ReviewedAt, List<DocumentDto> Documents);

public record UserSummaryDto(string Id, string FullName, string? Email, string? StudentIdNumber,
    bool EmailConfirmed, bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt);

public record UserDto(string Id, string FullName, string? Email, string? StudentIdNumber, IList<string> Roles);

public record AuthResponse(string Token, DateTime ExpiresAtUtc, UserDto User);

public record DuplicateGroupDto(string Key, List<UserSummaryDto> Users);

public record DashboardDto(int TotalScholarships, int ActiveScholarships, int OpenScholarships,
    int TotalApplications, int TotalAvailableSlots,
    Dictionary<ApplicationStatus, int> ApplicationsByStatus, List<ScholarshipDto> Scholarships);

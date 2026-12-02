namespace ScholarshipApi.Dtos;

/// <summary>Entities never leave the API directly (they contain navigation loops and internals); they are mapped here.</summary>
public static class Mapping
{
    public static ScholarshipDto ToDto(this Scholarship s) => new(s.Id, s.Name, s.Provider, s.Category, s.Description,
        s.Benefit, s.Requirements, s.GwaRequirement, s.StartDate, s.Deadline, s.TotalSlots, s.AvailableSlots,
        s.IsActive, s.IsVerified, s.IsFeatured, s.IsOpenAt(DateTime.Now));

    public static DocumentDto ToDto(this ApplicationDocument d) =>
        new(d.Id, d.OriginalFileName, d.ContentType, d.SizeBytes, $"/api/documents/{d.Id}");

    public static ApplicationDto ToDto(this ScholarshipApplication a) => new(a.Id, a.ScholarshipId, a.Scholarship?.Name,
        a.Status, a.ReviewerNotes, a.CreatedAt, a.ReviewedAt, a.Documents.Select(d => d.ToDto()).ToList());

    public static AdminApplicationDto ToAdminDto(this ScholarshipApplication a) => new(a.Id, a.ScholarshipId,
        a.Scholarship?.Name, a.ApplicantId, a.Applicant?.FullName, a.Applicant?.Email, a.Applicant?.StudentIdNumber,
        a.Status, a.ReviewerNotes, a.CreatedAt, a.ReviewedAt, a.Documents.Select(d => d.ToDto()).ToList());

    public static UserSummaryDto ToDto(this ApplicationUser u) => new(u.Id, u.FullName, u.Email, u.StudentIdNumber,
        u.EmailConfirmed, u.IsActive, u.CreatedAt, u.LastLoginAt);
}

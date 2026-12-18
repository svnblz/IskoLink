namespace IskoLink.ViewModels;

public record DeletedScholarshipRow(
    string Name, string Provider, DateTime? Deadline, int Requirements,
    int Drafts, int Applications, DateTime? DeletedAtUtc);

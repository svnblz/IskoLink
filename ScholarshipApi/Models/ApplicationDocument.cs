using System.ComponentModel.DataAnnotations;

namespace ScholarshipApi.Models;

public class ApplicationDocument : BaseEntity
{
    public int ApplicationId { get; set; }
    public ScholarshipApplication? Application { get; set; }

    [Required, StringLength(255)] public string OriginalFileName { get; set; } = string.Empty;
    [Required, StringLength(100)] public string StoredFileName { get; set; } = string.Empty;   // GUID name on disk
    [Required, StringLength(100)] public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}

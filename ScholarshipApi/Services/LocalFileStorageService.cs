namespace ScholarshipApi.Services;

/// <summary>
/// Stores uploads OUTSIDE wwwroot (App_Data/uploads/{userId}/{guid}.ext) so files can only be
/// reached through DocumentsController, which checks ownership.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png" };
    private readonly string _root;
    private readonly long _maxBytes;

    public LocalFileStorageService(IWebHostEnvironment env, IConfiguration config)
    {
        _root = Path.Combine(env.ContentRootPath, "App_Data", "uploads");
        _maxBytes = config.GetValue("Uploads:MaxFileSizeBytes", 5L * 1024 * 1024);
        Directory.CreateDirectory(_root);
    }

    public string? Validate(IFormFile file)
    {
        if (file.Length == 0) return $"'{file.FileName}' is empty.";
        if (file.Length > _maxBytes) return $"'{file.FileName}' exceeds {_maxBytes / (1024 * 1024)} MB.";
        if (!AllowedExtensions.Contains(Path.GetExtension(file.FileName))) return $"'{file.FileName}': only PDF, JPG or PNG allowed.";
        return null;
    }

    public async Task<ApplicationDocument> SaveAsync(IFormFile file, string ownerId)
    {
        var dir = Path.Combine(_root, ownerId);
        Directory.CreateDirectory(dir);
        var stored = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using (var fs = File.Create(Path.Combine(dir, stored)))
            await file.CopyToAsync(fs);

        return new ApplicationDocument
        {
            OriginalFileName = Path.GetFileName(file.FileName),
            StoredFileName = stored,
            ContentType = file.ContentType,
            SizeBytes = file.Length
        };
    }

    public string GetPhysicalPath(string ownerId, string storedFileName) =>
        Path.Combine(_root, ownerId, Path.GetFileName(storedFileName));   // GetFileName blocks path traversal

    public void Delete(string ownerId, string storedFileName)
    {
        var path = GetPhysicalPath(ownerId, storedFileName);
        if (File.Exists(path)) File.Delete(path);
    }

    public void DeleteAllForUser(string ownerId)
    {
        var dir = Path.Combine(_root, Path.GetFileName(ownerId));
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
    }
}

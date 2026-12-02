namespace ScholarshipApi.Controllers;

/// <summary>Download a document: the owner or an administrator only. Files are never publicly served.</summary>
[Route("api/documents"), Authorize]
public class DocumentsController : ApiControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _storage;

    public DocumentsController(ApplicationDbContext db, IFileStorageService storage) { _db = db; _storage = storage; }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Download(int id)
    {
        var doc = await _db.Documents.Include(d => d.Application).AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (doc?.Application is null) return NotFound();

        if (!User.IsInRole(AppRoles.Admin) && doc.Application.ApplicantId != UserId) return Forbid();

        var path = _storage.GetPhysicalPath(doc.Application.ApplicantId, doc.StoredFileName);
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, doc.ContentType, doc.OriginalFileName);
    }
}

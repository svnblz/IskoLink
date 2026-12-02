namespace ScholarshipApi.Controllers;

/// <summary>Administrator: view, filter and process applications.</summary>
[Route("api/admin/applications"), Authorize(Roles = AppRoles.Admin)]
public class AdminApplicationsController : ApiControllerBase
{
    private readonly IApplicationService _applications;
    public AdminApplicationsController(IApplicationService applications) => _applications = applications;

    /// <summary>GET /api/admin/applications?status=Pending&amp;scholarshipId=1&amp;search=juan</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] ApplicationFilter filter) =>
        Ok((await _applications.SearchAsync(filter)).Select(a => a.ToAdminDto()));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var app = await _applications.GetAsync(id);
        return app is null ? NotFound() : Ok(app.ToAdminDto());
    }

    /// <summary>Pending -> UnderReview / Approved / Rejected. Rejecting returns the slot.</summary>
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, StatusUpdateRequest request)
    {
        var result = await _applications.UpdateStatusAsync(id, request.Status, request.Notes, UserId);
        if (!result.Succeeded) return Fail(result.Error, result.Error == "Application not found." ? 404 : 400);
        return Ok((await _applications.GetAsync(id))!.ToAdminDto());
    }
}

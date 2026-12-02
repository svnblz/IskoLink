namespace ScholarshipApi.Controllers;

/// <summary>Applicant: submit applications, track status, view history.</summary>
[Route("api/applications"), Authorize(Roles = AppRoles.Applicant)]
public class ApplicationsController : ApiControllerBase
{
    private readonly IApplicationService _applications;
    public ApplicationsController(IApplicationService applications) => _applications = applications;

    /// <summary>Application history + current status of every application the applicant submitted.</summary>
    [HttpGet]
    public async Task<IActionResult> GetMine() =>
        Ok((await _applications.GetForApplicantAsync(UserId)).Select(a => a.ToDto()));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var app = await _applications.GetAsync(id);
        if (app is null) return NotFound();
        if (app.ApplicantId != UserId) return Forbid();      // applicants only see their own
        return Ok(app.ToDto());
    }

    /// <summary>multipart/form-data: scholarshipId + one or more files in "documents".</summary>
    [HttpPost, Consumes("multipart/form-data"), RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Submit([FromForm] SubmitApplicationRequest request)
    {
        var result = await _applications.SubmitAsync(UserId, request.ScholarshipId, request.Documents);
        if (!result.Succeeded) return Fail(result.Error, StatusCodes.Status409Conflict);

        var mine = await _applications.GetForApplicantAsync(UserId);
        var created = mine.First(a => a.ScholarshipId == request.ScholarshipId);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created.ToDto());
    }
}

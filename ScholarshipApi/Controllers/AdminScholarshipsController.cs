namespace ScholarshipApi.Controllers;

/// <summary>Administrator: create, edit, deactivate listings; set requirements, deadlines and slots.</summary>
[Route("api/admin/scholarships"), Authorize(Roles = AppRoles.Admin)]
public class AdminScholarshipsController : ApiControllerBase
{
    private readonly IScholarshipService _scholarships;
    public AdminScholarshipsController(IScholarshipService scholarships) => _scholarships = scholarships;

    /// <summary>All listings, including closed ones (historical records).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok((await _scholarships.GetAllAsync()).Select(s => s.ToDto()));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var s = await _scholarships.GetAsync(id);
        return s is null ? NotFound() : Ok(s.ToDto());
    }

    [HttpPost]
    public async Task<IActionResult> Create(ScholarshipRequest request)
    {
        var created = await _scholarships.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created.ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ScholarshipRequest request)
    {
        request.Id = id;
        var result = await _scholarships.UpdateAsync(request);
        if (!result.Succeeded) return Fail(result.Error, result.Error == "Scholarship not found." ? 404 : 400);
        return Ok((await _scholarships.GetAsync(id))!.ToDto());
    }

    /// <summary>"Delete" = set IsActive=false. The row and its applications are kept.</summary>
    [HttpPatch("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, SetActiveRequest request)
    {
        var result = await _scholarships.SetActiveAsync(id, request.IsActive);
        return result.Succeeded ? NoContent() : Fail(result.Error, StatusCodes.Status404NotFound);
    }
}

namespace ScholarshipApi.Controllers;

/// <summary>READ (public): applicants browse open scholarships.</summary>
[Route("api/scholarships"), AllowAnonymous]
public class ScholarshipsController : ApiControllerBase
{
    private readonly IScholarshipService _scholarships;
    public ScholarshipsController(IScholarshipService scholarships) => _scholarships = scholarships;

    [HttpGet]
    public async Task<IActionResult> GetOpen() =>
        Ok((await _scholarships.GetOpenAsync()).Select(s => s.ToDto()));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var s = await _scholarships.GetAsync(id);
        return s is null ? NotFound() : Ok(s.ToDto());
    }
}

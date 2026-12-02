namespace ScholarshipApi.Controllers;

/// <summary>Administrator: staff accounts, duplicate removal and stagnant-account purge.</summary>
[Route("api/admin/accounts"), Authorize(Roles = AppRoles.Admin)]
public class AdminAccountsController : ApiControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IAuthService _auth;
    private readonly IAccountCleanupService _cleanup;
    private readonly IConfiguration _config;

    public AdminAccountsController(UserManager<ApplicationUser> users, IAuthService auth,
        IAccountCleanupService cleanup, IConfiguration config)
    { _users = users; _auth = auth; _cleanup = cleanup; _config = config; }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok((await _users.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync()).Select(u => u.ToDto()));

    [HttpPost("staff")]
    public async Task<IActionResult> CreateStaff(CreateStaffRequest request)
    {
        var result = await _auth.CreateStaffAsync(request);
        return result.Succeeded ? StatusCode(StatusCodes.Status201Created, new { message = "Staff account created." })
                                : Fail(result.Error, StatusCodes.Status409Conflict);
    }

    /// <summary>Accounts that share a normalised email or student ID.</summary>
    [HttpGet("duplicates")]
    public async Task<IActionResult> Duplicates() =>
        Ok((await _cleanup.FindDuplicatesAsync()).Select(g => new DuplicateGroupDto(g.Key, g.Users.Select(u => u.ToDto()).ToList())));

    /// <summary>Removes the account, its applications and its uploaded files.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        if (id == UserId) return Fail("You cannot delete your own account.");
        return FromResult(await _cleanup.DeleteAccountAsync(id));
    }

    /// <summary>Manual trigger for the daily job (unverified/inactive accounts older than Cleanup:StagnantDays).</summary>
    [HttpPost("purge-stagnant")]
    public async Task<IActionResult> PurgeStagnant()
    {
        var days = _config.GetValue("Cleanup:StagnantDays", 90);
        return Ok(new { days, purged = await _cleanup.PurgeStagnantAsync(days) });
    }
}

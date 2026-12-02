namespace ScholarshipApi.Controllers;

/// <summary>Register, Login, Logout and AccessDenied (plus email verification and "me").</summary>
[Route("api/account")]
public class AccountController : ApiControllerBase
{
    private readonly IAuthService _auth;
    private readonly IWebHostEnvironment _env;

    public AccountController(IAuthService auth, IWebHostEnvironment env) { _auth = auth; _env = env; }

    // ---------------- REGISTER ----------------
    /// <summary>Unique email + student number, hashed password, Applicant role, verification email.</summary>
    [HttpPost("register"), AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        var outcome = await _auth.RegisterAsync(model, BuildConfirmUrl);
        if (!outcome.Succeeded) return Fail(outcome.Error, StatusCodes.Status409Conflict);

        return Ok(new
        {
            message = "Account created. Check your email for the verification link.",
            verificationUrl = _env.IsDevelopment() ? outcome.VerificationUrl : null   // local testing only
        });
    }

    [HttpGet("confirm-email"), AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail([FromQuery] string userId, [FromQuery] string token) =>
        FromResult(await _auth.ConfirmEmailAsync(userId, token), new { message = "Email verified. You can now log in." });

    [HttpPost("resend-confirmation"), AllowAnonymous]
    public async Task<IActionResult> ResendConfirmation(ResendConfirmationRequest request)
    {
        var outcome = await _auth.ResendConfirmationAsync(request.Email, BuildConfirmUrl);
        return Ok(new
        {
            message = "If the account exists and is unverified, a new link was sent.",
            verificationUrl = _env.IsDevelopment() ? outcome.VerificationUrl : null
        });
    }

    // ---------------- LOGIN ----------------
    /// <summary>Returns a JWT. Locks the account for 10 minutes after 5 wrong passwords.</summary>
    [HttpPost("login"), AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        var result = await _auth.LoginAsync(model);
        return result.Succeeded ? Ok(result.Response) : Fail(result.Error, StatusCodes.Status401Unauthorized);
    }

    // ---------------- LOGOUT ----------------
    /// <summary>Invalidates the current token (and any other token issued earlier). The client should also discard it.</summary>
    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await _auth.LogoutAsync(UserId);
        return NoContent();
    }

    // ---------------- ACCESS DENIED ----------------
    /// <summary>Same 403 JSON the API returns when a role check fails. A frontend can redirect here or show this message.</summary>
    [HttpGet("access-denied"), HttpPost("access-denied"), AllowAnonymous]
    public IActionResult AccessDenied() =>
        Fail("You do not have permission to access this resource.", StatusCodes.Status403Forbidden);

    [HttpGet("me"), Authorize]
    public async Task<IActionResult> Me()
    {
        var profile = await _auth.GetProfileAsync(UserId);
        return profile is null ? NotFound() : Ok(profile);
    }

    private string BuildConfirmUrl(string userId, string token) =>
        Url.Action(nameof(ConfirmEmail), "Account", new { userId, token }, Request.Scheme)!;
}

namespace ScholarshipApi.Services;

public interface IEmailService
{
    Task SendAsync(string toEmail, string subject, string htmlBody);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(ApplicationUser user, IEnumerable<string> roles);
}

public record RegisterOutcome(bool Succeeded, string? Error = null, string? VerificationUrl = null);
public record AuthResult(bool Succeeded, string? Error = null, AuthResponse? Response = null);

public interface IAuthService
{
    /// <param name="buildConfirmUrl">(userId, encodedToken) => absolute confirmation link; keeps URL knowledge in the controller.</param>
    Task<RegisterOutcome> RegisterAsync(RegisterViewModel request, Func<string, string, string> buildConfirmUrl);
    Task<ServiceResult> ConfirmEmailAsync(string userId, string token);
    Task<RegisterOutcome> ResendConfirmationAsync(string email, Func<string, string, string> buildConfirmUrl);
    Task<AuthResult> LoginAsync(LoginViewModel request);
    Task LogoutAsync(string userId);
    Task<ServiceResult> CreateStaffAsync(CreateStaffRequest request);
    Task<UserDto?> GetProfileAsync(string userId);
}

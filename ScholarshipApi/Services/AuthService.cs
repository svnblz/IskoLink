using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace ScholarshipApi.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ITokenService _tokens;
    private readonly IEmailService _email;

    public AuthService(UserManager<ApplicationUser> users, ITokenService tokens, IEmailService email)
    { _users = users; _tokens = tokens; _email = email; }

    // ---- CREATE: register an applicant ----
    public async Task<RegisterOutcome> RegisterAsync(RegisterViewModel r, Func<string, string, string> buildConfirmUrl)
    {
        var email = r.Email.Trim();
        var studentId = r.StudentNumber.Trim();

        if (await _users.FindByEmailAsync(email) is not null)
            return new RegisterOutcome(false, "This email is already registered.");
        if (await _users.Users.AnyAsync(u => u.StudentIdNumber == studentId))
            return new RegisterOutcome(false, "This student ID is already registered.");

        var user = new ApplicationUser { UserName = email, Email = email, FullName = $"{r.FirstName.Trim()} {r.LastName.Trim()}", StudentIdNumber = studentId };
        var created = await _users.CreateAsync(user, r.Password);   // Identity salts + hashes the password (PBKDF2)
        if (!created.Succeeded)
            return new RegisterOutcome(false, string.Join(" ", created.Errors.Select(e => e.Description)));

        await _users.AddToRoleAsync(user, AppRoles.Applicant);
        var url = await SendVerificationAsync(user, buildConfirmUrl);
        return new RegisterOutcome(true, null, url);
    }

    public async Task<ServiceResult> ConfirmEmailAsync(string userId, string token)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null) return ServiceResult.Fail("Invalid verification link.");
        try
        {
            var decoded = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            var result = await _users.ConfirmEmailAsync(user, decoded);
            return result.Succeeded ? ServiceResult.Ok() : ServiceResult.Fail("Verification link is invalid or expired.");
        }
        catch (FormatException) { return ServiceResult.Fail("Invalid verification link."); }
    }

    public async Task<RegisterOutcome> ResendConfirmationAsync(string email, Func<string, string, string> buildConfirmUrl)
    {
        var user = await _users.FindByEmailAsync(email.Trim());
        // same outcome whether or not the account exists (no account enumeration)
        if (user is null || user.EmailConfirmed) return new RegisterOutcome(true);
        return new RegisterOutcome(true, null, await SendVerificationAsync(user, buildConfirmUrl));
    }

    // ---- LOGIN ----
    public async Task<AuthResult> LoginAsync(LoginViewModel r)
    {
        const string invalid = "Invalid email or password.";
        var user = await _users.FindByEmailAsync(r.Email.Trim());
        if (user is null) return new AuthResult(false, invalid);

        if (await _users.IsLockedOutAsync(user))
            return new AuthResult(false, "Account locked after too many attempts. Try again in a few minutes.");

        if (!await _users.CheckPasswordAsync(user, r.Password))
        {
            await _users.AccessFailedAsync(user);   // counts toward lockout
            return new AuthResult(false, invalid);
        }
        if (!user.EmailConfirmed) return new AuthResult(false, "Please verify your email first.");
        if (!user.IsActive) return new AuthResult(false, "This account has been deactivated.");

        await _users.ResetAccessFailedCountAsync(user);
        user.LastLoginAt = DateTime.UtcNow;                // used by the 90-day inactive purge
        await _users.UpdateAsync(user);

        var roles = await _users.GetRolesAsync(user);
        var (token, expires) = _tokens.CreateToken(user, roles);
        return new AuthResult(true, null,
            new AuthResponse(token, expires, new UserDto(user.Id, user.FullName, user.Email, user.StudentIdNumber, roles)));
    }

    // ---- LOGOUT: changing the security stamp invalidates every token issued before now ----
    public async Task LogoutAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is not null) await _users.UpdateSecurityStampAsync(user);
    }

    // ---- CREATE: staff (administrator) account, by an admin ----
    public async Task<ServiceResult> CreateStaffAsync(CreateStaffRequest r)
    {
        var email = r.Email.Trim();
        if (await _users.FindByEmailAsync(email) is not null) return ServiceResult.Fail("This email is already registered.");

        var user = new ApplicationUser { UserName = email, Email = email, FullName = r.FullName.Trim(), EmailConfirmed = true };
        var created = await _users.CreateAsync(user, r.TemporaryPassword);
        if (!created.Succeeded) return ServiceResult.Fail(string.Join(" ", created.Errors.Select(e => e.Description)));

        await _users.AddToRoleAsync(user, AppRoles.Admin);
        return ServiceResult.Ok();
    }

    public async Task<UserDto?> GetProfileAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        return user is null ? null
            : new UserDto(user.Id, user.FullName, user.Email, user.StudentIdNumber, await _users.GetRolesAsync(user));
    }

    private async Task<string> SendVerificationAsync(ApplicationUser user, Func<string, string, string> buildConfirmUrl)
    {
        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var url = buildConfirmUrl(user.Id, encoded);
        await _email.SendAsync(user.Email!, "Verify your scholarship account",
            $"Hello {user.FullName},<br/>Please verify your email: <a href=\"{url}\">Verify now</a>");
        return url;
    }
}

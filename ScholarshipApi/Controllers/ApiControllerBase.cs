using System.Security.Claims;

namespace ScholarshipApi.Controllers;

/// <summary>Shared behaviour for every API controller (INHERITANCE): current user id + uniform error responses.</summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    protected IActionResult Fail(string? error, int status = StatusCodes.Status400BadRequest) =>
        Problem(detail: error, statusCode: status);

    protected IActionResult FromResult(ServiceResult result, object? okBody = null) =>
        result.Succeeded ? (okBody is null ? NoContent() : Ok(okBody)) : Fail(result.Error);
}

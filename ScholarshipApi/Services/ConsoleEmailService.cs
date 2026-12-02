namespace ScholarshipApi.Services;

/// <summary>Development sender: writes the email to the log. Replace with an SMTP/SendGrid class (same interface) in production.</summary>
public class ConsoleEmailService : IEmailService
{
    private readonly ILogger<ConsoleEmailService> _log;
    public ConsoleEmailService(ILogger<ConsoleEmailService> log) => _log = log;

    public Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        _log.LogInformation("EMAIL to {To} | {Subject}\n{Body}", toEmail, subject, htmlBody);
        return Task.CompletedTask;
    }
}

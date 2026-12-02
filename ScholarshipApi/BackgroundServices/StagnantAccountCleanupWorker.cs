namespace ScholarshipApi.BackgroundServices;

/// <summary>Runs daily; purges stagnant accounts (default 90 days) together with their files.</summary>
public class StagnantAccountCleanupWorker : BackgroundService   // INHERITANCE + POLYMORPHISM (override)
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _config;
    private readonly ILogger<StagnantAccountCleanupWorker> _log;

    public StagnantAccountCleanupWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<StagnantAccountCleanupWorker> log)
    { _scopes = scopes; _config = config; _log = log; }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var days = _config.GetValue("Cleanup:StagnantDays", 90);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        do
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var cleanup = scope.ServiceProvider.GetRequiredService<IAccountCleanupService>();
                var purged = await cleanup.PurgeStagnantAsync(days);
                _log.LogInformation("Stagnant account purge finished: {Count} removed.", purged);
            }
            catch (Exception ex) { _log.LogError(ex, "Stagnant account purge failed."); }
        } while (await timer.WaitForNextTickAsync(ct));
    }
}

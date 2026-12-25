using Microsoft.Extensions.Options;

namespace GitHubSearch.Api.Sessions;

/// <summary>
/// Background job that removes expired sessions on a timer, so memory does not grow
/// with users who never log out.
/// </summary>
public sealed class SessionCleanupService(
    ISessionStore store,
    IOptions<SessionOptions> options,
    TimeProvider timeProvider,
    ILogger<SessionCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(options.Value.CleanupIntervalMinutes);
        using var timer = new PeriodicTimer(interval, timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var removed = store.RemoveExpired();
            if (removed > 0)
            {
                logger.LogInformation("Removed {Count} expired session(s)", removed);
            }
        }
    }
}

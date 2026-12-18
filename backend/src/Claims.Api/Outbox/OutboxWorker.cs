using Microsoft.Extensions.Options;

namespace Claims.Api.Outbox;

/// <summary>Checks the outbox every few seconds for as long as the app runs.</summary>
public sealed class OutboxWorker(
    IServiceScopeFactory scopes, IOptions<OutboxOptions> options, ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.PollSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<OutboxProcessor>().ProcessPendingAsync(stoppingToken);
            }
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
            {
                // For example the database being briefly unavailable. Try again on the next tick.
                logger.LogError(e, "Checking the outbox failed");
            }
        }
    }
}

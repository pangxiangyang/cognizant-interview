using Claims.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Claims.Api.Outbox;

public sealed class OutboxOptions
{
    public int PollSeconds { get; init; } = 2;
    public int MaxAttempts { get; init; } = 10;
}

/// <summary>
/// Publishes waiting events, oldest first. An event is only marked done after it has been published, so a crash
/// in between means it is sent again. That is why handlers must cope with repeats.
/// </summary>
public sealed class OutboxProcessor(
    ClaimsDbContext db, IEventPublisher publisher, TimeProvider time, IOptions<OutboxOptions> options,
    ILogger<OutboxProcessor> logger)
{
    private const int BatchSize = 50;

    /// <returns>How many events were published.</returns>
    public async Task<int> ProcessPendingAsync(CancellationToken ct)
    {
        var pending = await db.Outbox
            .Where(m => m.ProcessedAt == null && m.Attempts < options.Value.MaxAttempts)
            .OrderBy(m => m.Id)
            .Take(BatchSize)
            .ToListAsync(ct);

        var published = 0;
        foreach (var message in pending)
        {
            try
            {
                await publisher.PublishAsync(message.Read(), ct);
                message.ProcessedAt = time.GetUtcNow();
                message.LastError = null;
                published++;
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                message.Attempts++;
                message.LastError = e.Message;
                logger.LogError(e, "Publishing outbox message {MessageId} failed (attempt {Attempt} of {MaxAttempts})",
                    message.Id, message.Attempts, options.Value.MaxAttempts);
            }

            await db.SaveChangesAsync(ct);
        }

        return published;
    }
}

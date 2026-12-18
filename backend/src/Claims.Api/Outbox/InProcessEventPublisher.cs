namespace Claims.Api.Outbox;

/// <summary>Hands each event to the handlers in this app. Each delivery gets its own scope and database context.</summary>
public sealed class InProcessEventPublisher(IServiceScopeFactory scopes) : IEventPublisher
{
    public async Task PublishAsync(ClaimStatusChanged change, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        foreach (var handler in scope.ServiceProvider.GetServices<IClaimStatusChangedHandler>())
            await handler.HandleAsync(change, ct);
    }
}

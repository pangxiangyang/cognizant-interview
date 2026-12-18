namespace Claims.Api.Outbox;

/// <summary>Where events go. Today that is handlers in this process; a Kafka producer would implement the same interface.</summary>
public interface IEventPublisher
{
    Task PublishAsync(ClaimStatusChanged change, CancellationToken ct);
}

/// <summary>
/// Something that reacts to claim changes. Events can arrive more than once, so handlers must cope with repeats.
/// </summary>
public interface IClaimStatusChangedHandler
{
    Task HandleAsync(ClaimStatusChanged change, CancellationToken ct);
}

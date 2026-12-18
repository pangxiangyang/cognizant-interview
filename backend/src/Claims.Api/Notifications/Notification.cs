namespace Claims.Api.Notifications;

public sealed class Notification
{
    public long Id { get; private set; }

    /// <summary>Unique, so the same event can never notify someone twice.</summary>
    public Guid EventId { get; init; }

    public Guid UserId { get; init; }
    public Guid ClaimId { get; init; }
    public required string Message { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

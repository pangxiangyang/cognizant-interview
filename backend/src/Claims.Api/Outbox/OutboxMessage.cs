using System.Text.Json;
using System.Text.Json.Serialization;

namespace Claims.Api.Outbox;

/// <summary>An event waiting to be published. It is saved in the same transaction as the change it describes.</summary>
public sealed class OutboxMessage
{
    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

    public long Id { get; private set; }
    public Guid ClaimId { get; private set; }
    public string Payload { get; private set; } = "";
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }

    public static OutboxMessage For(ClaimStatusChanged change) => new()
    {
        ClaimId = change.ClaimId,
        Payload = JsonSerializer.Serialize(change, Json),
        OccurredAt = change.At
    };

    public ClaimStatusChanged Read() => JsonSerializer.Deserialize<ClaimStatusChanged>(Payload, Json)!;
}

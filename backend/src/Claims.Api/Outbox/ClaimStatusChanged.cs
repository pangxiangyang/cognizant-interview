using Claims.Domain;

namespace Claims.Api.Outbox;

/// <summary>
/// The message other modules react to. It carries what they need, so they don't have to read claims tables.
/// </summary>
public sealed record ClaimStatusChanged(
    Guid EventId, Guid ClaimId, Guid ClaimantId, ClaimStatus? From, ClaimStatus To, string? Note, DateTimeOffset At);

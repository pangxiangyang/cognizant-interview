namespace Claims.Domain;

/// <summary>One step in the claim's timeline. <c>From</c> is null for the initial submission.</summary>
public sealed record StatusChange(
    ClaimStatus? From, ClaimStatus To, Guid ChangedBy, DateTimeOffset At, string? Note);

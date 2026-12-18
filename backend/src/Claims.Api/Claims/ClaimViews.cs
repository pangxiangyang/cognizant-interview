using Claims.Domain;

namespace Claims.Api.Claims;

public sealed record TimelineEntry(ClaimStatus Status, DateTimeOffset At, string? Note);

/// <summary>What a claimant sees. It leaves out the reserve on purpose: that figure is internal.</summary>
public sealed record MyClaim(
    Guid Id,
    string PolicyNumber,
    string Description,
    DateTimeOffset IncidentAt,
    DateTimeOffset SubmittedAt,
    string Currency,
    decimal EstimatedAmount,
    decimal? ApprovedAmount,
    ClaimStatus Status,
    IReadOnlyList<TimelineEntry> Timeline)
{
    public static MyClaim From(Claim c) => new(
        c.Id, c.PolicyNumber, c.Description, c.IncidentAt, c.SubmittedAt, c.Currency,
        c.EstimatedAmount, c.ApprovedAmount, c.Status, c.Timeline());
}

public sealed record StaffClaim(
    Guid Id,
    string PolicyNumber,
    string Market,
    string ClaimantName,
    string? OfficerName,
    bool AssignedToMe,
    string Description,
    DateTimeOffset IncidentAt,
    DateTimeOffset SubmittedAt,
    bool IsOverdue,
    string Currency,
    decimal EstimatedAmount,
    decimal? Reserve,
    decimal? ApprovedAmount,
    ClaimStatus Status,
    IReadOnlyList<TimelineEntry> Timeline)
{
    public static StaffClaim From(Claim c, IReadOnlyDictionary<Guid, string> names, Guid viewerId, bool isOverdue) => new(
        c.Id, c.PolicyNumber, c.Market, names[c.ClaimantId],
        c.AssignedOfficerId is { } officer ? names[officer] : null,
        c.AssignedOfficerId == viewerId,
        c.Description, c.IncidentAt, c.SubmittedAt, isOverdue, c.Currency,
        c.EstimatedAmount, c.Reserve, c.ApprovedAmount, c.Status, c.Timeline());
}

internal static class ClaimTimeline
{
    public static IReadOnlyList<TimelineEntry> Timeline(this Claim claim) =>
        claim.History.OrderBy(h => h.At).Select(h => new TimelineEntry(h.To, h.At, h.Note)).ToList();
}

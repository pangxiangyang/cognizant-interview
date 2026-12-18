namespace Claims.Domain;

public sealed record OfficerWorkload(
    Guid OfficerId,
    int UnderReview,
    int WaitingOnClaimant,
    int AwaitingPayment,
    int Overdue,
    int Settled,
    double? AverageDaysToSettle);

/// <summary>How much work the team has, who is holding it, and how quickly it gets settled.</summary>
public sealed record TeamWorkload(int Unassigned, int UnassignedOverdue, IReadOnlyList<OfficerWorkload> Officers)
{
    /// <summary>
    /// Overdue means the team has had the claim too long. Waiting on the claimant doesn't count against them.
    /// </summary>
    public static bool IsOverdue(Claim claim, DateTimeOffset now, TimeSpan overdueAfter) =>
        claim.Status is ClaimStatus.Submitted or ClaimStatus.UnderReview or ClaimStatus.Approved
        && now - claim.SubmittedAt > overdueAfter;

    public static TeamWorkload Calculate(
        IReadOnlyCollection<Claim> claims, DateTimeOffset now, TimeSpan overdueAfter)
    {
        var unassigned = claims.Where(c => c.AssignedOfficerId is null).ToList();

        var officers = claims
            .Where(c => c.AssignedOfficerId is not null)
            .GroupBy(c => c.AssignedOfficerId!.Value)
            .Select(g => new OfficerWorkload(
                g.Key,
                UnderReview: g.Count(c => c.Status == ClaimStatus.UnderReview),
                WaitingOnClaimant: g.Count(c => c.Status == ClaimStatus.InfoRequested),
                AwaitingPayment: g.Count(c => c.Status == ClaimStatus.Approved),
                Overdue: g.Count(c => IsOverdue(c, now, overdueAfter)),
                Settled: g.Count(c => c.Status == ClaimStatus.Settled),
                AverageDaysToSettle: g.Average(c => (c.SettledAt - c.SubmittedAt)?.TotalDays)))
            .ToList();

        return new TeamWorkload(
            unassigned.Count, unassigned.Count(c => IsOverdue(c, now, overdueAfter)), officers);
    }
}

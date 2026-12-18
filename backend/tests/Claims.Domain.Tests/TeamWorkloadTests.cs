using Claims.Domain;
using static Claims.Domain.Tests.ClaimFactory;

namespace Claims.Domain.Tests;

public class TeamWorkloadTests
{
    private static readonly TimeSpan OverdueAfter = TimeSpan.FromDays(7);
    private static readonly DateTimeOffset EightDaysOn = Now.AddDays(8);

    private static TeamWorkload Calculate(DateTimeOffset now, params Claim[] claims) =>
        TeamWorkload.Calculate(claims, now, OverdueAfter);

    [Fact]
    public void Claim_remembers_when_it_was_submitted_and_settled()
    {
        var claim = Claim.Submit(Details(), Now);
        claim.PickUp(Officer, Now.AddDays(1));
        claim.SetReserve(Officer, 5000m);
        claim.Approve(Officer, 4500m, Now.AddDays(2));
        Assert.Null(claim.SettledAt);

        claim.Settle(Officer, Now.AddDays(3));

        Assert.Equal(Now, claim.SubmittedAt);
        Assert.Equal(Now.AddDays(3), claim.SettledAt);
    }

    [Fact]
    public void Unassigned_claims_are_counted_separately_from_officers()
    {
        var workload = Calculate(Now, InStatus(ClaimStatus.Submitted), InStatus(ClaimStatus.Submitted));

        Assert.Equal(2, workload.Unassigned);
        Assert.Empty(workload.Officers);
    }

    [Fact]
    public void Officers_open_claims_are_split_by_who_has_to_act_next()
    {
        var officer = Assert.Single(Calculate(Now,
            InStatus(ClaimStatus.UnderReview),
            InStatus(ClaimStatus.UnderReview),
            InStatus(ClaimStatus.InfoRequested),
            InStatus(ClaimStatus.Approved),
            InStatus(ClaimStatus.Rejected)).Officers);

        Assert.Equal(Officer, officer.OfficerId);
        Assert.Equal(2, officer.UnderReview);
        Assert.Equal(1, officer.WaitingOnClaimant);
        Assert.Equal(1, officer.AwaitingPayment);
        Assert.Equal(0, officer.Settled);
        Assert.Null(officer.AverageDaysToSettle);
    }

    [Theory]
    [InlineData(ClaimStatus.Submitted, true)]
    [InlineData(ClaimStatus.UnderReview, true)]
    [InlineData(ClaimStatus.Approved, true)]
    [InlineData(ClaimStatus.InfoRequested, false)] // the claimant is holding it up, not the team
    [InlineData(ClaimStatus.Rejected, false)]
    [InlineData(ClaimStatus.Settled, false)]
    public void Only_claims_the_team_is_holding_up_become_overdue(ClaimStatus status, bool overdue) =>
        Assert.Equal(overdue, TeamWorkload.IsOverdue(InStatus(status), EightDaysOn, OverdueAfter));

    [Fact]
    public void Claim_is_not_overdue_on_the_last_allowed_day() =>
        Assert.False(TeamWorkload.IsOverdue(InStatus(ClaimStatus.Submitted), Now.AddDays(7), OverdueAfter));

    [Fact]
    public void Overdue_claims_are_counted_for_the_queue_and_for_each_officer()
    {
        var workload = Calculate(EightDaysOn,
            InStatus(ClaimStatus.Submitted), InStatus(ClaimStatus.UnderReview), InStatus(ClaimStatus.Approved));

        Assert.Equal(1, workload.UnassignedOverdue);
        Assert.Equal(2, Assert.Single(workload.Officers).Overdue);
    }

    [Fact]
    public void Average_days_to_settle_runs_from_submission_to_settlement()
    {
        var officer = Assert.Single(Calculate(EightDaysOn, SettledAfter(days: 2), SettledAfter(days: 5)).Officers);

        Assert.Equal(2, officer.Settled);
        Assert.Equal(3.5, officer.AverageDaysToSettle);
    }

    private static Claim SettledAfter(int days)
    {
        var claim = InStatus(ClaimStatus.Approved);
        claim.Settle(Officer, Now.AddDays(days));
        return claim;
    }
}

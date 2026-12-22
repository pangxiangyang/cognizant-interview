using Claims.Domain;
using static Claims.Domain.Tests.ClaimFactory;

namespace Claims.Domain.Tests;

/// <summary>
/// The whole lifecycle in one place: every action tried from every status. Anything missing from
/// <see cref="Allowed"/> must be refused and leave the claim as it was.
/// </summary>
public class ClaimLifecycleTests
{
    private static readonly Dictionary<string, Action<Claim>> Actions = new()
    {
        ["PickUp"] = c => c.PickUp(Officer, Now),
        ["RequestInfo"] = c => c.RequestInfo(Officer, "Please send photos", Now),
        ["ProvideInfo"] = c => c.ProvideInfo(Claimant, "Photos attached", Now),
        ["Approve"] = c => c.Approve(Officer, 4500m, Now),
        ["Reject"] = c => c.Reject(Officer, "Policy lapsed", Now),
        ["Settle"] = c => c.Settle(Officer, Now)
    };

    private static readonly Dictionary<(ClaimStatus From, string Action), ClaimStatus> Allowed = new()
    {
        [(ClaimStatus.Submitted, "PickUp")] = ClaimStatus.UnderReview,
        [(ClaimStatus.UnderReview, "RequestInfo")] = ClaimStatus.InfoRequested,
        [(ClaimStatus.UnderReview, "Approve")] = ClaimStatus.Approved,
        [(ClaimStatus.UnderReview, "Reject")] = ClaimStatus.Rejected,
        [(ClaimStatus.InfoRequested, "ProvideInfo")] = ClaimStatus.UnderReview,
        [(ClaimStatus.Approved, "Settle")] = ClaimStatus.Settled
    };

    public static TheoryData<ClaimStatus, string> EveryActionFromEveryStatus()
    {
        var cases = new TheoryData<ClaimStatus, string>();
        foreach (var from in Enum.GetValues<ClaimStatus>())
            foreach (var action in Actions.Keys)
                cases.Add(from, action);
        return cases;
    }

    [Theory]
    [MemberData(nameof(EveryActionFromEveryStatus))]
    public void Claim_only_moves_along_the_allowed_transitions(ClaimStatus from, string action)
    {
        var claim = InStatus(from);
        var stepsBefore = claim.History.Count;

        if (Allowed.TryGetValue((from, action), out var to))
        {
            Actions[action](claim);

            Assert.Equal(to, claim.Status);
            Assert.Equal(stepsBefore + 1, claim.History.Count);
            Assert.Equal((from, to), (claim.History[^1].From!.Value, claim.History[^1].To));
        }
        else
        {
            Assert.Throws<ClaimRuleException>(() => Actions[action](claim));

            Assert.Equal(from, claim.Status);
            Assert.Equal(stepsBefore, claim.History.Count);
        }
    }

    [Fact]
    public void Claim_can_go_from_submission_to_settlement_with_a_question_on_the_way()
    {
        var claim = Claim.Submit(Details(), Now);

        claim.PickUp(Officer, Now);
        claim.RequestInfo(Officer, "Please send photos", Now);
        claim.ProvideInfo(Claimant, "Photos attached", Now);
        claim.SetReserve(Officer, 5000m);
        claim.Approve(Officer, 4500m, Now);
        claim.Settle(Officer, Now);

        Assert.Equal(
            [
                ClaimStatus.Submitted, ClaimStatus.UnderReview, ClaimStatus.InfoRequested,
                ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled
            ],
            claim.History.Select(step => step.To));
    }
}

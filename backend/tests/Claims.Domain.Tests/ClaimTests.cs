using Claims.Domain;
using static Claims.Domain.Tests.ClaimFactory;

namespace Claims.Domain.Tests;

public class ClaimTests
{
    // --- Submitting ---

    [Fact]
    public void New_claim_is_submitted_and_unassigned()
    {
        var claim = Claim.Submit(Details(), Now);

        Assert.Equal(ClaimStatus.Submitted, claim.Status);
        Assert.Null(claim.AssignedOfficerId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Estimate_must_be_positive(int estimate) =>
        Assert.Throws<ClaimRuleException>(() => Claim.Submit(Details(estimate), Now));

    [Fact]
    public void Incident_cannot_be_in_the_future() =>
        Assert.Throws<ClaimRuleException>(() =>
            Claim.Submit(Details() with { IncidentAt = Now.AddMinutes(1) }, Now));

    [Fact]
    public void Description_is_required() =>
        Assert.Throws<ClaimRuleException>(() => Claim.Submit(Details() with { Description = " " }, Now));

    [Fact]
    public void Policy_number_is_required() =>
        Assert.Throws<ClaimRuleException>(() => Claim.Submit(Details() with { PolicyNumber = "" }, Now));

    [Fact]
    public void Market_is_required() =>
        Assert.Throws<ClaimRuleException>(() => Claim.Submit(Details(market: ""), Now));

    [Fact]
    public void Currency_is_required() =>
        Assert.Throws<ClaimRuleException>(() => Claim.Submit(Details(currency: ""), Now));

    // --- Picking up ---

    [Fact]
    public void Picking_up_assigns_the_officer_and_starts_review()
    {
        var claim = InStatus(ClaimStatus.Submitted);

        claim.PickUp(Officer, Now);

        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        Assert.Equal(Officer, claim.AssignedOfficerId);
    }

    [Fact]
    public void Second_officer_cannot_take_over_a_claim_by_picking_it_up()
    {
        var claim = InStatus(ClaimStatus.UnderReview);

        Assert.Throws<ClaimRuleException>(() => claim.PickUp(OtherOfficer, Now));
        Assert.Equal(Officer, claim.AssignedOfficerId);
    }

    // --- Only the assigned officer can act ---

    [Fact]
    public void Other_officer_cannot_set_the_reserve() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.UnderReview).SetReserve(OtherOfficer, 1m));

    [Fact]
    public void Other_officer_cannot_request_info() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.UnderReview).RequestInfo(OtherOfficer, "Why?", Now));

    [Fact]
    public void Other_officer_cannot_approve() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.UnderReview).Approve(OtherOfficer, 1m, Now));

    [Fact]
    public void Other_officer_cannot_reject() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.UnderReview).Reject(OtherOfficer, "No", Now));

    [Fact]
    public void Other_officer_cannot_settle() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.Approved).Settle(OtherOfficer, Now));

    // --- Reserve ---

    [Theory]
    [InlineData(ClaimStatus.UnderReview)]
    [InlineData(ClaimStatus.InfoRequested)]
    public void Reserve_can_be_revised_while_the_claim_is_being_assessed(ClaimStatus status)
    {
        var claim = InStatus(status, reserve: 5000m);

        claim.SetReserve(Officer, 7000m);

        Assert.Equal(7000m, claim.Reserve);
    }

    [Theory]
    [InlineData(ClaimStatus.Approved)]
    [InlineData(ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.Settled)]
    public void Reserve_is_locked_after_a_decision(ClaimStatus status) =>
        Assert.Throws<ClaimRuleException>(() => InStatus(status).SetReserve(Officer, 7000m));

    [Fact]
    public void Reserve_cannot_be_negative() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.UnderReview).SetReserve(Officer, -1m));

    // --- Requesting information ---

    [Fact]
    public void Requesting_info_puts_the_claim_on_hold_for_the_claimant()
    {
        var claim = InStatus(ClaimStatus.UnderReview);

        claim.RequestInfo(Officer, "Please send photos", Now);

        Assert.Equal(ClaimStatus.InfoRequested, claim.Status);
    }

    [Fact]
    public void Claimants_answer_returns_the_claim_to_the_same_officer()
    {
        var claim = InStatus(ClaimStatus.InfoRequested);

        claim.ProvideInfo(Claimant, "Photos attached", Now);

        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        Assert.Equal(Officer, claim.AssignedOfficerId);
    }

    [Fact]
    public void Someone_else_cannot_answer_for_the_claimant() =>
        Assert.Throws<ClaimRuleException>(() =>
            InStatus(ClaimStatus.InfoRequested).ProvideInfo(Guid.NewGuid(), "Hi", Now));

    [Fact]
    public void Claimant_cannot_provide_info_that_was_not_requested() =>
        Assert.Throws<ClaimRuleException>(() =>
            InStatus(ClaimStatus.UnderReview).ProvideInfo(Claimant, "Hi", Now));

    // --- Deciding ---

    [Fact]
    public void Approving_records_the_agreed_amount()
    {
        var claim = InStatus(ClaimStatus.UnderReview);

        claim.Approve(Officer, 4500m, Now);

        Assert.Equal(ClaimStatus.Approved, claim.Status);
        Assert.Equal(4500m, claim.ApprovedAmount);
    }

    [Fact]
    public void Claim_must_be_assessed_before_it_can_be_approved()
    {
        var claim = InStatus(ClaimStatus.Submitted);
        claim.PickUp(Officer, Now);

        Assert.Throws<ClaimRuleException>(() => claim.Approve(Officer, 4500m, Now));
    }

    [Fact]
    public void Approved_amount_must_be_positive() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.UnderReview).Approve(Officer, 0m, Now));

    [Fact]
    public void Approved_amount_cannot_exceed_the_reserve()
    {
        var claim = InStatus(ClaimStatus.UnderReview, reserve: 5000m);

        Assert.Throws<ClaimRuleException>(() => claim.Approve(Officer, 5000.01m, Now));
        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
    }

    [Fact]
    public void Full_reserve_can_be_approved()
    {
        var claim = InStatus(ClaimStatus.UnderReview, reserve: 5000m);

        claim.Approve(Officer, 5000m, Now);

        Assert.Equal(5000m, claim.ApprovedAmount);
    }

    [Fact]
    public void Claim_cannot_be_approved_while_waiting_for_the_claimant() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.InfoRequested).Approve(Officer, 1m, Now));

    [Fact]
    public void Rejecting_closes_the_claim_with_the_reason_in_its_timeline()
    {
        var claim = InStatus(ClaimStatus.UnderReview);

        claim.Reject(Officer, "Policy lapsed", Now);

        Assert.Equal(ClaimStatus.Rejected, claim.Status);
        Assert.Equal("Policy lapsed", claim.History[^1].Note);
    }

    [Fact]
    public void Rejection_needs_a_reason() =>
        Assert.Throws<ClaimRuleException>(() => InStatus(ClaimStatus.UnderReview).Reject(Officer, " ", Now));

    [Theory]
    [InlineData(ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.Settled)]
    public void Closed_claim_cannot_be_approved(ClaimStatus status) =>
        Assert.Throws<ClaimRuleException>(() => InStatus(status).Approve(Officer, 1m, Now));

    // --- Settling ---

    [Fact]
    public void Approved_claim_can_be_settled()
    {
        var claim = InStatus(ClaimStatus.Approved);

        claim.Settle(Officer, Now);

        Assert.Equal(ClaimStatus.Settled, claim.Status);
    }

    [Theory]
    [InlineData(ClaimStatus.UnderReview)]
    [InlineData(ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.Settled)]
    public void Only_an_approved_claim_can_be_settled(ClaimStatus status) =>
        Assert.Throws<ClaimRuleException>(() => InStatus(status).Settle(Officer, Now));

    // --- Timeline ---

    [Fact]
    public void Timeline_records_each_step_and_who_did_it()
    {
        var claim = Claim.Submit(Details(), Now);
        claim.PickUp(Officer, Now.AddHours(1));

        Assert.Equal(
            [
                new StatusChange(null, ClaimStatus.Submitted, Claimant, Now, null),
                new StatusChange(ClaimStatus.Submitted, ClaimStatus.UnderReview, Officer, Now.AddHours(1), null)
            ],
            claim.History);
    }

    [Fact]
    public void Refused_action_leaves_no_trace_in_the_timeline()
    {
        var claim = InStatus(ClaimStatus.UnderReview);
        var stepsBefore = claim.History.Count;

        Assert.Throws<ClaimRuleException>(() => claim.Settle(Officer, Now));

        Assert.Equal(stepsBefore, claim.History.Count);
    }
}

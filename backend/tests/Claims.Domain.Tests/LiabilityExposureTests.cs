using Claims.Domain;
using static Claims.Domain.Tests.ClaimFactory;

namespace Claims.Domain.Tests;

public class LiabilityExposureTests
{
    private static LiabilityExposure ExposureOf(params Claim[] claims) =>
        Assert.Single(LiabilityExposure.Calculate(claims));

    [Fact]
    public void Unassessed_claim_counts_at_the_claimants_estimate()
    {
        var exposure = ExposureOf(InStatus(ClaimStatus.Submitted, estimate: 6000m));

        Assert.Equal(6000m, exposure.Unassessed);
        Assert.Equal(6000m, exposure.Total);
    }

    [Fact]
    public void Picked_up_claim_stays_unassessed_until_a_reserve_is_set()
    {
        var claim = InStatus(ClaimStatus.Submitted, estimate: 6000m);
        claim.PickUp(Officer, Now);

        Assert.Equal(6000m, ExposureOf(claim).Unassessed);
    }

    [Theory]
    [InlineData(ClaimStatus.UnderReview)]
    [InlineData(ClaimStatus.InfoRequested)]
    public void Reserve_replaces_the_estimate(ClaimStatus status)
    {
        var exposure = ExposureOf(InStatus(status, estimate: 6000m, reserve: 5000m));

        Assert.Equal(0m, exposure.Unassessed);
        Assert.Equal(5000m, exposure.Reserved);
        Assert.Equal(5000m, exposure.Total);
    }

    [Fact]
    public void Zero_reserve_counts_as_assessed()
    {
        var exposure = ExposureOf(InStatus(ClaimStatus.UnderReview, estimate: 6000m, reserve: 0m));

        Assert.Equal(0m, exposure.Total);
    }

    [Fact]
    public void Approved_amount_replaces_the_reserve_until_it_is_paid()
    {
        var exposure = ExposureOf(InStatus(ClaimStatus.Approved, reserve: 5000m, approved: 4500m));

        Assert.Equal(0m, exposure.Reserved);
        Assert.Equal(4500m, exposure.ApprovedUnpaid);
        Assert.Equal(4500m, exposure.Total);
    }

    [Theory]
    [InlineData(ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.Settled)]
    public void Closed_claims_carry_no_exposure(ClaimStatus status) =>
        Assert.Empty(LiabilityExposure.Calculate([InStatus(status)]));

    [Fact]
    public void Matches_the_worked_example()
    {
        var exposure = ExposureOf(
            InStatus(ClaimStatus.UnderReview, reserve: 5000m),
            InStatus(ClaimStatus.Approved, approved: 3000m),
            InStatus(ClaimStatus.Settled, approved: 2000m),
            InStatus(ClaimStatus.Rejected, estimate: 4000m),
            InStatus(ClaimStatus.Submitted, estimate: 6000m));

        Assert.Equal(14000m, exposure.Total);
        Assert.Equal(6000m, exposure.Unassessed);
    }

    [Fact]
    public void Markets_and_currencies_are_never_added_together()
    {
        var exposures = LiabilityExposure.Calculate(
        [
            InStatus(ClaimStatus.Submitted, estimate: 1000m, market: "SG", currency: "SGD"),
            InStatus(ClaimStatus.Submitted, estimate: 2000m, market: "SG", currency: "USD"),
            InStatus(ClaimStatus.Submitted, estimate: 30000m, market: "TH", currency: "THB")
        ]);

        Assert.Equal(
            [("SG", "SGD", 1000m), ("SG", "USD", 2000m), ("TH", "THB", 30000m)],
            exposures.Select(e => (e.Market, e.Currency, e.Total)));
    }
}

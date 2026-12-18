using Claims.Domain;

namespace Claims.Domain.Tests;

/// <summary>Builds claims in a given state by walking the real workflow.</summary>
internal static class ClaimFactory
{
    public static readonly Guid Claimant = Guid.NewGuid();
    public static readonly Guid Officer = Guid.NewGuid();
    public static readonly Guid OtherOfficer = Guid.NewGuid();
    public static readonly DateTimeOffset Now = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

    public static NewClaim Details(
        decimal estimate = 6000m, string market = "SG", string currency = "SGD") =>
        new(Claimant, "POL-1001", market, currency, Now.AddDays(-1), "Rear-ended at a junction", estimate);

    public static Claim InStatus(
        ClaimStatus status,
        decimal estimate = 6000m,
        decimal reserve = 5000m,
        decimal approved = 4500m,
        string market = "SG",
        string currency = "SGD")
    {
        var claim = Claim.Submit(Details(estimate, market, currency), Now);
        if (status == ClaimStatus.Submitted) return claim;

        claim.PickUp(Officer, Now);
        claim.SetReserve(Officer, reserve);

        switch (status)
        {
            case ClaimStatus.InfoRequested:
                claim.RequestInfo(Officer, "Please send photos", Now);
                break;
            case ClaimStatus.Rejected:
                claim.Reject(Officer, "Policy lapsed", Now);
                break;
            case ClaimStatus.Approved:
                claim.Approve(Officer, approved, Now);
                break;
            case ClaimStatus.Settled:
                claim.Approve(Officer, approved, Now);
                claim.Settle(Officer, Now);
                break;
        }

        return claim;
    }
}

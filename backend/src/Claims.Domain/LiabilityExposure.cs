namespace Claims.Domain;

/// <summary>
/// What the insurer may still have to pay on its open claims, for one market and currency.
/// Each claim counts once, at its best known figure: approved amount, else reserve, else the claimant's estimate.
/// </summary>
public sealed record LiabilityExposure(
    string Market, string Currency, decimal Unassessed, decimal Reserved, decimal ApprovedUnpaid)
{
    public decimal Total => Unassessed + Reserved + ApprovedUnpaid;

    public static IReadOnlyList<LiabilityExposure> Calculate(IEnumerable<Claim> claims) =>
        claims
            .Where(c => c.Status is not (ClaimStatus.Rejected or ClaimStatus.Settled))
            .GroupBy(c => (c.Market, c.Currency))
            .OrderBy(g => g.Key.Market, StringComparer.Ordinal)
            .ThenBy(g => g.Key.Currency, StringComparer.Ordinal)
            .Select(g => new LiabilityExposure(
                g.Key.Market,
                g.Key.Currency,
                Unassessed: g.Where(c => c.ApprovedAmount is null && c.Reserve is null).Sum(c => c.EstimatedAmount),
                Reserved: g.Where(c => c.ApprovedAmount is null).Sum(c => c.Reserve ?? 0),
                ApprovedUnpaid: g.Sum(c => c.ApprovedAmount ?? 0)))
            .ToList();
}

namespace Claims.Domain;

public sealed record NewClaim(
    Guid ClaimantId,
    string PolicyNumber,
    string Market,
    string Currency,
    DateTimeOffset IncidentAt,
    string Description,
    decimal EstimatedAmount);

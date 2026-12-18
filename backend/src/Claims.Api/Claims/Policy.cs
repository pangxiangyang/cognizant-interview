namespace Claims.Api.Claims;

/// <summary>A motor policy. It decides the market and currency of every claim made on it.</summary>
public sealed class Policy
{
    public required string PolicyNumber { get; init; }
    public Guid HolderId { get; init; }
    public required string Market { get; init; }
    public required string Currency { get; init; }
    public required string Vehicle { get; init; }
}

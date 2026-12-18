namespace Claims.Domain;

/// <summary>
/// A motor claim and the rules for moving it through its life:
/// Submitted -> UnderReview (&lt;-> InfoRequested) -> Approved -> Settled, or UnderReview -> Rejected.
/// All amounts are in the claim's own <see cref="Currency"/>.
/// </summary>
public sealed class Claim
{
    private readonly List<StatusChange> _history = [];

    private Claim() { } // used by EF Core when loading from the database

    private Claim(NewClaim details, DateTimeOffset submittedAt)
    {
        Id = Guid.NewGuid();
        ClaimantId = details.ClaimantId;
        PolicyNumber = details.PolicyNumber;
        Market = details.Market;
        Currency = details.Currency;
        IncidentAt = details.IncidentAt;
        Description = details.Description;
        EstimatedAmount = details.EstimatedAmount;
        SubmittedAt = submittedAt;
    }

    public Guid Id { get; private set; }
    public Guid ClaimantId { get; private set; }
    public string PolicyNumber { get; private set; } = null!;
    public string Market { get; private set; } = null!;
    public string Currency { get; private set; } = null!;
    public DateTimeOffset IncidentAt { get; private set; }
    public string Description { get; private set; } = null!;

    /// <summary>What the claimant thinks the damage will cost.</summary>
    public decimal EstimatedAmount { get; private set; }

    public ClaimStatus Status { get; private set; }
    public Guid? AssignedOfficerId { get; private set; }

    /// <summary>What the officer expects to pay out. Null until the claim has been assessed.</summary>
    public decimal? Reserve { get; private set; }

    public decimal? ApprovedAmount { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public DateTimeOffset? SettledAt { get; private set; }
    public IReadOnlyList<StatusChange> History => _history;

    public static Claim Submit(NewClaim details, DateTimeOffset now)
    {
        RequireText(details.PolicyNumber, "Policy number");
        RequireText(details.Market, "Market");
        RequireText(details.Currency, "Currency");
        RequireText(details.Description, "Description");
        Require(details.EstimatedAmount > 0, "Estimated amount must be more than zero.");
        Require(details.IncidentAt <= now, "Incident date cannot be in the future.");

        var claim = new Claim(details, now);
        claim._history.Add(new StatusChange(null, ClaimStatus.Submitted, details.ClaimantId, now, null));
        return claim;
    }

    public void PickUp(Guid officerId, DateTimeOffset now)
    {
        RequireStatus("picked up", ClaimStatus.Submitted);

        AssignedOfficerId = officerId;
        MoveTo(ClaimStatus.UnderReview, officerId, now);
    }

    public void SetReserve(Guid officerId, decimal amount)
    {
        RequireAssignedOfficer(officerId);
        RequireStatus("assessed", ClaimStatus.UnderReview, ClaimStatus.InfoRequested);
        Require(amount >= 0, "Reserve cannot be negative.");

        Reserve = amount;
    }

    public void RequestInfo(Guid officerId, string question, DateTimeOffset now)
    {
        RequireAssignedOfficer(officerId);
        RequireStatus("put on hold for information", ClaimStatus.UnderReview);
        RequireText(question, "Question");

        MoveTo(ClaimStatus.InfoRequested, officerId, now, question);
    }

    public void ProvideInfo(Guid claimantId, string answer, DateTimeOffset now)
    {
        Require(claimantId == ClaimantId, "Only the claimant can provide information on this claim.");
        RequireStatus("updated with information", ClaimStatus.InfoRequested);
        RequireText(answer, "Answer");

        MoveTo(ClaimStatus.UnderReview, claimantId, now, answer);
    }

    public void Approve(Guid officerId, decimal amount, DateTimeOffset now)
    {
        RequireAssignedOfficer(officerId);
        RequireStatus("approved", ClaimStatus.UnderReview);
        Require(Reserve is not null, "Set a reserve before approving the claim.");
        Require(amount > 0, "Approved amount must be more than zero.");
        Require(amount <= Reserve, "Approved amount cannot be more than the reserve. Raise the reserve first.");

        ApprovedAmount = amount;
        MoveTo(ClaimStatus.Approved, officerId, now);
    }

    public void Reject(Guid officerId, string reason, DateTimeOffset now)
    {
        RequireAssignedOfficer(officerId);
        RequireStatus("rejected", ClaimStatus.UnderReview);
        RequireText(reason, "Rejection reason");

        MoveTo(ClaimStatus.Rejected, officerId, now, reason);
    }

    public void Settle(Guid officerId, DateTimeOffset now)
    {
        RequireAssignedOfficer(officerId);
        RequireStatus("settled", ClaimStatus.Approved);

        SettledAt = now;
        MoveTo(ClaimStatus.Settled, officerId, now);
    }

    private void MoveTo(ClaimStatus next, Guid changedBy, DateTimeOffset now, string? note = null)
    {
        _history.Add(new StatusChange(Status, next, changedBy, now, note));
        Status = next;
    }

    private void RequireAssignedOfficer(Guid officerId) =>
        Require(officerId == AssignedOfficerId, "Only the assigned officer can do this.");

    private void RequireStatus(string action, params ClaimStatus[] allowed) =>
        Require(allowed.Contains(Status), $"A claim that is {Status} cannot be {action}.");

    private static void RequireText(string value, string name) =>
        Require(!string.IsNullOrWhiteSpace(value), $"{name} is required.");

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new ClaimRuleException(message);
    }
}

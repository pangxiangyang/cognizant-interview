using Claims.Api.Data;
using Claims.Api.Outbox;
using Claims.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Notifications;

/// <summary>Tells the claimant whenever their claim moves.</summary>
public sealed class ClaimNotificationHandler(ClaimsDbContext db) : IClaimStatusChangedHandler
{
    public async Task HandleAsync(ClaimStatusChanged change, CancellationToken ct)
    {
        if (await db.Notifications.AnyAsync(n => n.EventId == change.EventId, ct)) return;

        db.Notifications.Add(new Notification
        {
            EventId = change.EventId,
            UserId = change.ClaimantId,
            ClaimId = change.ClaimId,
            Message = MessageFor(change),
            CreatedAt = change.At
        });
        await db.SaveChangesAsync(ct);
    }

    private static string MessageFor(ClaimStatusChanged change) => change switch
    {
        { To: ClaimStatus.Submitted } => "We've received your claim.",
        { To: ClaimStatus.UnderReview, From: ClaimStatus.InfoRequested } =>
            "Thanks, we've received your information and are back to reviewing your claim.",
        { To: ClaimStatus.UnderReview } => "An officer has started reviewing your claim.",
        { To: ClaimStatus.InfoRequested } => $"We need more information: {change.Note}",
        { To: ClaimStatus.Approved } => "Your claim has been approved.",
        { To: ClaimStatus.Rejected } => $"Your claim has been rejected: {change.Note}",
        { To: ClaimStatus.Settled } => "Your claim has been paid.",
        _ => $"Your claim is now {change.To}."
    };
}

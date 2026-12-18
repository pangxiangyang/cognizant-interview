using Claims.Api.Auth;
using Claims.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using ClaimsPrincipal = System.Security.Claims.ClaimsPrincipal;

namespace Claims.Api.Notifications;

public sealed record NotificationView(Guid ClaimId, string Message, DateTimeOffset CreatedAt);

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/my/notifications", GetMine)
            .RequireAuthorization(nameof(Role.Claimant)).WithTags("Claimant").WithName("GetMyNotifications");

    private static async Task<Ok<List<NotificationView>>> GetMine(
        ClaimsPrincipal user, ClaimsDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        return TypedResults.Ok(await db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .Select(n => new NotificationView(n.ClaimId, n.Message, n.CreatedAt))
            .ToListAsync(ct));
    }
}

using System.Linq.Expressions;
using Claims.Api.Auth;
using Claims.Api.Data;
using Claims.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Claims.Api.Claims;

public sealed class WorkloadOptions
{
    public int OverdueAfterDays { get; init; } = 7;
    public TimeSpan OverdueAfter => TimeSpan.FromDays(OverdueAfterDays);
}

/// <summary>Loads claims for staff, and runs the signed-in officer's actions on them.</summary>
public sealed class StaffClaims(
    ClaimsDbContext db, IHttpContextAccessor http, TimeProvider time, IOptions<WorkloadOptions> options)
{
    public async Task<Ok<List<StaffClaim>>> List(Expression<Func<Claim, bool>> filter, CancellationToken ct)
    {
        var claims = await db.Claims.AsNoTracking().Where(filter).OrderBy(c => c.SubmittedAt).ToListAsync(ct);
        var names = await Names(ct);
        return TypedResults.Ok(claims.Select(c => View(c, names)).ToList());
    }

    /// <summary>
    /// Unassigned claims, oldest first. Pages start after a given claim instead of at a page number, so nothing is
    /// skipped when a colleague picks up a claim in between. The Id settles the order of claims submitted together.
    /// </summary>
    public async Task<Results<Ok<QueuePage>, NotFound>> Queue(Guid? after, int limit, CancellationToken ct)
    {
        var queue = db.Claims.AsNoTracking().Where(c => c.AssignedOfficerId == null);

        if (after is { } lastSeen)
        {
            // Looked up among all claims, because it may have been picked up since
            var submittedAt = await db.Claims
                .Where(c => c.Id == lastSeen).Select(c => (DateTimeOffset?)c.SubmittedAt).SingleOrDefaultAsync(ct);
            if (submittedAt is null) return TypedResults.NotFound();

            queue = queue.Where(c => c.SubmittedAt > submittedAt
                || (c.SubmittedAt == submittedAt && c.Id.CompareTo(lastSeen) > 0));
        }

        // One extra claim tells us whether there is another page
        var claims = await queue.OrderBy(c => c.SubmittedAt).ThenBy(c => c.Id).Take(limit + 1).ToListAsync(ct);
        var names = await Names(ct);
        var page = claims.Take(limit).Select(c => View(c, names)).ToList();
        return TypedResults.Ok(new QueuePage(page, claims.Count > limit ? page[^1].Id : null));
    }

    public async Task<Results<Ok<StaffClaim>, NotFound>> Get(Guid id, CancellationToken ct) =>
        await db.Claims.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct) is { } claim
            ? TypedResults.Ok(View(claim, await Names(ct)))
            : TypedResults.NotFound();

    public async Task<Results<Ok<StaffClaim>, NotFound>> Act(
        Guid id, Action<Claim, Guid, DateTimeOffset> action, CancellationToken ct)
    {
        if (await db.Claims.SingleOrDefaultAsync(c => c.Id == id, ct) is not { } claim)
            return TypedResults.NotFound();

        action(claim, OfficerId, time.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(View(claim, await Names(ct)));
    }

    private Guid OfficerId => http.HttpContext!.User.UserId();

    private StaffClaim View(Claim claim, IReadOnlyDictionary<Guid, string> names) =>
        StaffClaim.From(claim, names, OfficerId,
            TeamWorkload.IsOverdue(claim, time.GetUtcNow(), options.Value.OverdueAfter));

    private Task<Dictionary<Guid, string>> Names(CancellationToken ct) =>
        db.Users.ToDictionaryAsync(u => u.Id, u => u.DisplayName, ct);
}

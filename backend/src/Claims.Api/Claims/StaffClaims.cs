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

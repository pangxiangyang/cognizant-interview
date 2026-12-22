using System.ComponentModel.DataAnnotations;
using Claims.Api.Auth;
using Claims.Api.Data;
using Claims.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ClaimsPrincipal = System.Security.Claims.ClaimsPrincipal;

namespace Claims.Api.Claims;

public sealed record AmountRequest(decimal Amount);

public sealed record RequestInfoRequest([Required, MaxLength(2000)] string Question);

public sealed record RejectRequest([Required, MaxLength(2000)] string Reason);

public sealed record OfficerWorkloadView(
    string OfficerName, int UnderReview, int WaitingOnClaimant, int AwaitingPayment, int Overdue, int Settled,
    double? AverageDaysToSettle);

public sealed record TeamWorkloadView(
    int Unassigned, int UnassignedOverdue, IReadOnlyList<OfficerWorkloadView> Officers);

/// <summary>
/// One page of the queue. <c>Next</c> is the claim to pass as <c>after</c> to get the page that follows, or null
/// on the last page.
/// </summary>
public sealed record QueuePage(IReadOnlyList<StaffClaim> Claims, Guid? Next);

public static class StaffEndpoints
{
    public static void MapStaffEndpoints(this IEndpointRouteBuilder app)
    {
        var staff = app.MapGroup("/api/staff").RequireRole(Role.Officer).WithTags("Staff");

        staff.MapGet("/queue", (
                Guid? after, StaffClaims claims, CancellationToken ct, [Range(1, 100)] int limit = 20) =>
            claims.Queue(after, limit, ct)).WithName("GetQueue")
            .ProducesValidationProblem();

        staff.MapGet("/claims", (ClaimsPrincipal user, StaffClaims claims, CancellationToken ct) =>
        {
            var officerId = user.UserId();
            return claims.List(c => c.AssignedOfficerId == officerId, ct);
        }).WithName("GetAssignedClaims");

        staff.MapGet("/claims/{id:guid}", (Guid id, StaffClaims claims, CancellationToken ct) =>
            claims.Get(id, ct)).WithName("GetStaffClaim");

        staff.MapGet("/workload", GetWorkload).WithName("GetWorkload");
        staff.MapGet("/liability", GetLiability).WithName("GetLiability");

        var action = staff.MapGroup("/claims/{id:guid}")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict);

        action.MapPost("/pick-up", (Guid id, StaffClaims claims, CancellationToken ct) =>
            claims.Act(id, (c, officer, now) => c.PickUp(officer, now), ct)).WithName("PickUpClaim");

        action.MapPut("/reserve", (Guid id, AmountRequest body, StaffClaims claims, CancellationToken ct) =>
            claims.Act(id, (c, officer, _) => c.SetReserve(officer, body.Amount), ct)).WithName("SetReserve")
            .ProducesValidationProblem();

        action.MapPost("/request-info", (Guid id, RequestInfoRequest body, StaffClaims claims, CancellationToken ct) =>
            claims.Act(id, (c, officer, now) => c.RequestInfo(officer, body.Question, now), ct)).WithName("RequestInfo")
            .ProducesValidationProblem();

        action.MapPost("/approve", (Guid id, AmountRequest body, StaffClaims claims, CancellationToken ct) =>
            claims.Act(id, (c, officer, now) => c.Approve(officer, body.Amount, now), ct)).WithName("ApproveClaim")
            .ProducesValidationProblem();

        action.MapPost("/reject", (Guid id, RejectRequest body, StaffClaims claims, CancellationToken ct) =>
            claims.Act(id, (c, officer, now) => c.Reject(officer, body.Reason, now), ct)).WithName("RejectClaim")
            .ProducesValidationProblem();

        action.MapPost("/settle", (Guid id, StaffClaims claims, CancellationToken ct) =>
            claims.Act(id, (c, officer, now) => c.Settle(officer, now), ct)).WithName("SettleClaim");
    }

    // Both dashboards load claims and run the tested domain rules in memory. That is fine at this size.
    // At real volume they would become SQL queries, or a read model fed by the claim events.
    private static async Task<Ok<TeamWorkloadView>> GetWorkload(
        ClaimsDbContext db, TimeProvider time, IOptions<WorkloadOptions> options, CancellationToken ct)
    {
        var claims = await db.Claims.AsNoTracking().ToListAsync(ct);
        var names = await db.Users.ToDictionaryAsync(u => u.Id, u => u.DisplayName, ct);
        var workload = TeamWorkload.Calculate(claims, time.GetUtcNow(), options.Value.OverdueAfter);

        return TypedResults.Ok(new TeamWorkloadView(
            workload.Unassigned,
            workload.UnassignedOverdue,
            workload.Officers
                .Select(o => new OfficerWorkloadView(names[o.OfficerId], o.UnderReview, o.WaitingOnClaimant,
                    o.AwaitingPayment, o.Overdue, o.Settled,
                    o.AverageDaysToSettle is { } days ? Math.Round(days, 1) : null))
                .OrderBy(o => o.OfficerName)
                .ToList()));
    }

    private static async Task<Ok<IReadOnlyList<LiabilityExposure>>> GetLiability(
        ClaimsDbContext db, CancellationToken ct)
    {
        var open = await db.Claims.AsNoTracking()
            .Where(c => c.Status != ClaimStatus.Rejected && c.Status != ClaimStatus.Settled)
            .ToListAsync(ct);
        return TypedResults.Ok(LiabilityExposure.Calculate(open));
    }
}

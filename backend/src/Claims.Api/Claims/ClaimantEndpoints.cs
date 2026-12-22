using System.ComponentModel.DataAnnotations;
using Claims.Api.Auth;
using Claims.Api.Data;
using Claims.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using ClaimsPrincipal = System.Security.Claims.ClaimsPrincipal;

namespace Claims.Api.Claims;

public sealed record SubmitClaimRequest(
    [Required, MaxLength(50)] string PolicyNumber,
    DateTimeOffset IncidentAt,
    [Required, MaxLength(2000)] string Description,
    decimal EstimatedAmount);

public sealed record ProvideInfoRequest([Required, MaxLength(2000)] string Answer);

public sealed record MyPolicy(string PolicyNumber, string Vehicle, string Market, string Currency);

public static class ClaimantEndpoints
{
    public static void MapClaimantEndpoints(this IEndpointRouteBuilder app)
    {
        var my = app.MapGroup("/api/my").RequireRole(Role.Claimant).WithTags("Claimant");

        my.MapGet("/policies", GetPolicies).WithName("GetMyPolicies");
        my.MapGet("/claims", GetClaims).WithName("GetMyClaims");
        my.MapGet("/claims/{id:guid}", GetClaim).WithName("GetMyClaim");
        my.MapPost("/claims", Submit).WithName("SubmitClaim")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        my.MapPost("/claims/{id:guid}/info", ProvideInfo).WithName("ProvideInfo")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Ok<List<MyPolicy>>> GetPolicies(
        ClaimsPrincipal user, ClaimsDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        return TypedResults.Ok(await db.Policies
            .Where(p => p.HolderId == userId)
            .Select(p => new MyPolicy(p.PolicyNumber, p.Vehicle, p.Market, p.Currency))
            .ToListAsync(ct));
    }

    private static async Task<Ok<List<MyClaim>>> GetClaims(
        ClaimsPrincipal user, ClaimsDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        var claims = await db.Claims.AsNoTracking()
            .Where(c => c.ClaimantId == userId)
            .OrderByDescending(c => c.SubmittedAt)
            .ToListAsync(ct);
        return TypedResults.Ok(claims.Select(MyClaim.From).ToList());
    }

    private static async Task<Results<Ok<MyClaim>, NotFound>> GetClaim(
        Guid id, ClaimsPrincipal user, ClaimsDbContext db, CancellationToken ct) =>
        await FindOwnClaim(db, id, user, ct) is { } claim
            ? TypedResults.Ok(MyClaim.From(claim))
            : TypedResults.NotFound();

    private static async Task<Created<MyClaim>> Submit(
        SubmitClaimRequest request, ClaimsPrincipal user, ClaimsDbContext db, TimeProvider time, CancellationToken ct)
    {
        var userId = user.UserId();
        var policy = await db.Policies.AsNoTracking()
            .SingleOrDefaultAsync(p => p.PolicyNumber == request.PolicyNumber && p.HolderId == userId, ct)
            ?? throw new ClaimRuleException("You don't have a policy with that number.");

        var claim = Claim.Submit(
            new NewClaim(userId, policy.PolicyNumber, policy.Market, policy.Currency,
                request.IncidentAt, request.Description, request.EstimatedAmount),
            time.GetUtcNow());

        db.Claims.Add(claim);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/my/claims/{claim.Id}", MyClaim.From(claim));
    }

    private static async Task<Results<Ok<MyClaim>, NotFound>> ProvideInfo(
        Guid id, ProvideInfoRequest request, ClaimsPrincipal user, ClaimsDbContext db, TimeProvider time,
        CancellationToken ct)
    {
        if (await FindOwnClaim(db, id, user, ct) is not { } claim) return TypedResults.NotFound();

        claim.ProvideInfo(user.UserId(), request.Answer, time.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(MyClaim.From(claim));
    }

    // Someone else's claim looks the same as one that doesn't exist
    private static Task<Claim?> FindOwnClaim(ClaimsDbContext db, Guid id, ClaimsPrincipal user, CancellationToken ct)
    {
        var userId = user.UserId();
        return db.Claims.SingleOrDefaultAsync(c => c.Id == id && c.ClaimantId == userId, ct);
    }
}

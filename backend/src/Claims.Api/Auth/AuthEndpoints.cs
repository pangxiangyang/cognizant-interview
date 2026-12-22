using System.ComponentModel.DataAnnotations;
using Claims.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Auth;

public sealed record LoginRequest([Required, MaxLength(50)] string Username, [Required, MaxLength(100)] string Password);

public sealed record LoginResponse(string Token, string DisplayName, Role Role);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/login", Login).WithName("Login").WithTags("Auth")
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

    private static async Task<Results<Ok<LoginResponse>, UnauthorizedHttpResult>> Login(
        LoginRequest request, ClaimsDbContext db, IPasswordHasher<User> hasher, TokenIssuer tokens,
        TimeProvider time, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Username == request.Username, ct);

        // Same answer for a wrong username and a wrong password
        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return TypedResults.Unauthorized();

        return TypedResults.Ok(new LoginResponse(tokens.Issue(user, time.GetUtcNow()), user.DisplayName, user.Role));
    }
}

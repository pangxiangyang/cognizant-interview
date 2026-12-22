using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Claims.Api.Auth;

public static class AuthSetup
{
    public static void AddTokenAuth(this WebApplicationBuilder builder)
    {
        var tokens = new TokenIssuer(new SymmetricSecurityKey(SigningKey(builder)));
        builder.Services.AddSingleton(tokens);
        builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = tokens.ValidationParameters;
        });

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(nameof(Role.Claimant), p => p.RequireRole(nameof(Role.Claimant)))
            .AddPolicy(nameof(Role.Officer), p => p.RequireRole(nameof(Role.Officer)));
    }

    /// <summary>Only lets this role in, and lists the two refusals in the OpenAPI spec.</summary>
    public static TBuilder RequireRole<TBuilder>(this TBuilder endpoints, Role role)
        where TBuilder : IEndpointConventionBuilder =>
        endpoints.RequireAuthorization(role.ToString()).WithMetadata(
            new ProducesResponseTypeMetadata(StatusCodes.Status401Unauthorized, typeof(void)),
            new ProducesResponseTypeMetadata(StatusCodes.Status403Forbidden, typeof(void)));

    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    // Development gets a new random key on each start, so no secret lives in the repo.
    // The cost is that everyone has to log in again after a restart.
    private static byte[] SigningKey(WebApplicationBuilder builder) =>
        builder.Configuration["Jwt:Key"] is { Length: > 0 } key
            ? Encoding.UTF8.GetBytes(key)
            : builder.Environment.IsDevelopment()
                ? RandomNumberGenerator.GetBytes(32)
                : throw new InvalidOperationException("Jwt:Key must be configured outside Development.");
}

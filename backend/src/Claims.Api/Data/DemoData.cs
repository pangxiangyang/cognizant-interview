using Claims.Api.Auth;
using Claims.Api.Claims;
using Claims.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Data;

/// <summary>Fake users, policies and claims for local development. Never runs outside Development.</summary>
public static class DemoData
{
    private const string Password = "Demo123!";

    private static readonly User Mei = NewUser("mei", "Mei Tan", Role.Claimant);
    private static readonly User Arjun = NewUser("arjun", "Arjun Rao", Role.Claimant);
    private static readonly User Olivia = NewUser("olivia", "Olivia Lim", Role.Officer);
    private static readonly User Daniel = NewUser("daniel", "Daniel Koh", Role.Officer);

    private static readonly Policy SgPolicy = new()
    {
        PolicyNumber = "SG-MOTOR-1001", HolderId = Mei.Id, Market = "SG", Currency = "SGD", Vehicle = "Toyota Corolla"
    };

    private static readonly Policy ThPolicy = new()
    {
        PolicyNumber = "TH-MOTOR-2001", HolderId = Arjun.Id, Market = "TH", Currency = "THB", Vehicle = "Honda City"
    };

    public static async Task SeedAsync(
        ClaimsDbContext db, IPasswordHasher<User> hasher, bool seedClaims, DateTimeOffset now)
    {
        if (await db.Users.AnyAsync()) return;

        foreach (var user in new[] { Mei, Arjun, Olivia, Daniel })
        {
            user.PasswordHash = hasher.HashPassword(user, Password);
            db.Users.Add(user);
        }

        db.Policies.AddRange(SgPolicy, ThPolicy);
        if (seedClaims) db.Claims.AddRange(DemoClaims(now));
        await db.SaveChangesAsync();
    }

    private static IEnumerable<Claim> DemoClaims(DateTimeOffset now)
    {
        // New, and nobody has looked at it yet
        yield return Submit(SgPolicy, "Scratched door in a car park", 1200m, now.AddDays(-1));

        // Sitting in the queue for too long
        yield return Submit(ThPolicy, "Windscreen cracked by a stone", 9000m, now.AddDays(-10));

        var underReview = Submit(SgPolicy, "Rear-ended at a junction", 6000m, now.AddDays(-4));
        underReview.PickUp(Olivia.Id, now.AddDays(-3));
        underReview.SetReserve(Olivia.Id, 5000m);
        yield return underReview;

        var waiting = Submit(ThPolicy, "Side mirror knocked off", 4500m, now.AddDays(-5));
        waiting.PickUp(Daniel.Id, now.AddDays(-4));
        waiting.RequestInfo(Daniel.Id, "Please send photos of the damage.", now.AddDays(-4).AddHours(1));
        yield return waiting;

        var approved = Submit(SgPolicy, "Front bumper damaged", 3500m, now.AddDays(-9));
        approved.PickUp(Daniel.Id, now.AddDays(-8));
        approved.SetReserve(Daniel.Id, 3200m);
        approved.Approve(Daniel.Id, 3000m, now.AddDays(-6));
        yield return approved;

        var settled = Submit(ThPolicy, "Flood damage to the engine", 60000m, now.AddDays(-20));
        settled.PickUp(Olivia.Id, now.AddDays(-19));
        settled.SetReserve(Olivia.Id, 55000m);
        settled.Approve(Olivia.Id, 52000m, now.AddDays(-16));
        settled.Settle(Olivia.Id, now.AddDays(-14));
        yield return settled;
    }

    private static Claim Submit(Policy policy, string description, decimal estimate, DateTimeOffset at) =>
        Claim.Submit(
            new NewClaim(policy.HolderId, policy.PolicyNumber, policy.Market, policy.Currency,
                at.AddHours(-6), description, estimate),
            at);

    private static User NewUser(string username, string displayName, Role role) =>
        new() { Id = Guid.NewGuid(), Username = username, DisplayName = displayName, Role = role };
}

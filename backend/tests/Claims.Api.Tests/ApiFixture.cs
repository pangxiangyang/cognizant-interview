using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Claims.Api.Data;
using Claims.Api.Outbox;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Claims.Api.Tests;

[CollectionDefinition(nameof(ApiCollection))]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>;

/// <summary>Runs the real API against its own database on the local SQL Server Express.</summary>
public sealed class ApiFixture : WebApplicationFactory<Program>
{
    public const string Mei = "mei";         // claimant, Singapore policy
    public const string Arjun = "arjun";     // claimant, Thailand policy
    public const string Olivia = "olivia";   // officer
    public const string Daniel = "daniel";   // officer

    private const string ConnectionString =
        @"Server=localhost\SQLEXPRESS;Database=ClaimsPlatform_Tests;Trusted_Connection=True;TrustServerCertificate=True";

    /// <summary>Starts every run from an empty database. The app creates and seeds it on startup.</summary>
    public ApiFixture()
    {
        using var db = new ClaimsDbContext(
            new DbContextOptionsBuilder<ClaimsDbContext>().UseSqlServer(ConnectionString).Options);
        db.Database.EnsureDeleted();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Claims", ConnectionString);
        builder.UseSetting("DemoData:SeedClaims", "false");

        // Tests run the outbox themselves, so the background worker would only get in the way
        builder.ConfigureTestServices(services =>
            services.Remove(services.Single(s => s.ImplementationType == typeof(OutboxWorker))));
    }

    public async Task<HttpClient> LoginAsync(string username)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password = "Demo123!" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonNode>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (string)body!["token"]!);
        return client;
    }
}

internal static class Http
{
    public static async Task<JsonNode> GetJson(this HttpClient client, string url) =>
        await Read(await client.GetAsync(url), HttpStatusCode.OK);

    public static async Task<JsonNode> Post(
        this HttpClient client, string url, object? body = null, HttpStatusCode expected = HttpStatusCode.OK) =>
        await Read(await client.PostAsJsonAsync(url, body ?? new { }), expected);

    public static async Task<JsonNode> Put(
        this HttpClient client, string url, object body, HttpStatusCode expected = HttpStatusCode.OK) =>
        await Read(await client.PutAsJsonAsync(url, body), expected);

    public static async Task<Guid> SubmitClaim(
        this HttpClient claimant, string policy = "SG-MOTOR-1001", decimal estimate = 6000m)
    {
        var claim = await claimant.Post("/api/my/claims", NewClaim(policy, estimate), HttpStatusCode.Created);
        return (Guid)claim["id"]!;
    }

    /// <summary>Follows the queue's pages to the end and returns the claim IDs in order.</summary>
    public static async Task<List<Guid>> WholeQueue(this HttpClient officer, int limit = 100)
    {
        var ids = new List<Guid>();
        var url = $"/api/staff/queue?limit={limit}";
        for (var next = url; next is not null;)
        {
            var page = await officer.GetJson(next);
            ids.AddRange(page["claims"]!.AsArray().Select(c => (Guid)c!["id"]!));
            next = page["next"] is { } after ? $"{url}&after={after}" : null;
        }
        return ids;
    }

    public static object NewClaim(string policy = "SG-MOTOR-1001", decimal estimate = 6000m) => new
    {
        policyNumber = policy,
        incidentAt = DateTimeOffset.UtcNow.AddDays(-1),
        description = "Rear-ended at a junction",
        estimatedAmount = estimate
    };

    private static async Task<JsonNode> Read(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(expected == response.StatusCode, $"Expected {expected}, got {response.StatusCode}: {text}");
        return JsonNode.Parse(text)!;
    }
}

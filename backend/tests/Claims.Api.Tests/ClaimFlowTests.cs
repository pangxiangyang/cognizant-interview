using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Claims.Api.Auth;
using Claims.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Claims.Api.Tests;

[Collection(nameof(ApiCollection))]
public class ClaimFlowTests(ApiFixture api)
{
    [Fact]
    public async Task Claim_goes_from_submission_to_settlement()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);

        var id = await mei.SubmitClaim();
        Assert.Contains(id, await olivia.WholeQueue());

        await olivia.Post($"/api/staff/claims/{id}/pick-up");
        await olivia.Put($"/api/staff/claims/{id}/reserve", new { amount = 5000 });
        await olivia.Post($"/api/staff/claims/{id}/request-info", new { question = "Photos please" });
        await mei.Post($"/api/my/claims/{id}/info", new { answer = "Photos attached" });
        await olivia.Post($"/api/staff/claims/{id}/approve", new { amount = 4500 });
        await olivia.Post($"/api/staff/claims/{id}/settle");

        var claim = await mei.GetJson($"/api/my/claims/{id}");
        Assert.Equal("Settled", (string)claim["status"]!);
        Assert.Equal(4500m, (decimal)claim["approvedAmount"]!);
        Assert.Equal(
            ["Submitted", "UnderReview", "InfoRequested", "UnderReview", "Approved", "Settled"],
            claim["timeline"]!.AsArray().Select(s => (string)s!["status"]!));
    }

    [Fact]
    public async Task Rejected_claimant_sees_the_reason()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var id = await mei.SubmitClaim();
        await olivia.Post($"/api/staff/claims/{id}/pick-up");

        await olivia.Post($"/api/staff/claims/{id}/reject", new { reason = "Policy lapsed" });

        var timeline = (await mei.GetJson($"/api/my/claims/{id}"))["timeline"]!.AsArray();
        Assert.Equal("Policy lapsed", (string)timeline[^1]!["note"]!);
    }

    [Fact]
    public async Task Picked_up_claim_moves_from_the_queue_to_the_officers_list()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var daniel = await api.LoginAsync(ApiFixture.Daniel);
        var id = await mei.SubmitClaim();

        await olivia.Post($"/api/staff/claims/{id}/pick-up");

        Assert.DoesNotContain(id, await olivia.WholeQueue());
        Assert.Contains(id, Ids(await olivia.GetJson("/api/staff/claims")));
        Assert.DoesNotContain(id, Ids(await daniel.GetJson("/api/staff/claims")));
    }

    [Fact]
    public async Task Staff_can_tell_whether_a_claim_is_theirs()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var daniel = await api.LoginAsync(ApiFixture.Daniel);
        var id = await mei.SubmitClaim();

        var pickedUp = await olivia.Post($"/api/staff/claims/{id}/pick-up");

        Assert.True((bool?)pickedUp["assignedToMe"]);
        Assert.False((bool?)(await daniel.GetJson($"/api/staff/claims/{id}"))["assignedToMe"]);
    }

    [Fact]
    public async Task Broken_rule_is_explained_to_the_caller()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var id = await mei.SubmitClaim();
        await olivia.Post($"/api/staff/claims/{id}/pick-up");
        await olivia.Put($"/api/staff/claims/{id}/reserve", new { amount = 5000 });

        var problem = await olivia.Post(
            $"/api/staff/claims/{id}/approve", new { amount = 5001 }, HttpStatusCode.UnprocessableEntity);

        Assert.Contains("Raise the reserve first", (string)problem["detail"]!);
    }

    [Fact]
    public async Task Text_too_long_for_the_database_is_a_bad_request()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);

        await mei.Post("/api/my/claims", new
        {
            policyNumber = "SG-MOTOR-1001",
            incidentAt = DateTimeOffset.UtcNow.AddDays(-1),
            description = new string('x', 2001),
            estimatedAmount = 100
        }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Amount_that_is_not_a_number_is_a_bad_request()
    {
        var olivia = await api.LoginAsync(ApiFixture.Olivia);

        var problem = await olivia.Put(
            $"/api/staff/claims/{Guid.NewGuid()}/reserve", new { amount = "abc" }, HttpStatusCode.BadRequest);

        Assert.Contains("couldn't be read", (string)problem["detail"]!);
    }

    [Fact]
    public async Task Only_one_of_two_officers_gets_the_claim_when_both_pick_it_up_at_once()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var daniel = await api.LoginAsync(ApiFixture.Daniel);
        var id = await mei.SubmitClaim();

        var responses = await Task.WhenAll(
            olivia.PostAsJsonAsync($"/api/staff/claims/{id}/pick-up", new { }),
            daniel.PostAsJsonAsync($"/api/staff/claims/{id}/pick-up", new { }));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, r =>
            r.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Saving_over_someone_elses_change_is_refused()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var id = await mei.SubmitClaim();
        await using var first = api.Services.CreateAsyncScope();
        await using var second = api.Services.CreateAsyncScope();
        var firstDb = first.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var secondDb = second.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var officers = await firstDb.Users.Where(u => u.Role == Role.Officer).Select(u => u.Id).ToListAsync();
        var firstCopy = await firstDb.Claims.SingleAsync(c => c.Id == id);
        var secondCopy = await secondDb.Claims.SingleAsync(c => c.Id == id);

        firstCopy.PickUp(officers[0], DateTimeOffset.UtcNow);
        await firstDb.SaveChangesAsync();
        secondCopy.PickUp(officers[1], DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
    }

    [Fact]
    public async Task Liability_shows_a_new_claim_as_unassessed_in_its_own_market()
    {
        var arjun = await api.LoginAsync(ApiFixture.Arjun);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var before = await ThaiUnassessed(olivia);

        await arjun.SubmitClaim("TH-MOTOR-2001", 30000m);

        Assert.Equal(before + 30000m, await ThaiUnassessed(olivia));
    }

    [Fact]
    public async Task Workload_shows_each_officers_open_claims_by_name()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var daniel = await api.LoginAsync(ApiFixture.Daniel);
        var id = await mei.SubmitClaim();
        await daniel.Post($"/api/staff/claims/{id}/pick-up");

        var officers = (await daniel.GetJson("/api/staff/workload"))["officers"]!.AsArray();

        var mine = Assert.Single(officers, o => (string)o!["officerName"]! == "Daniel Koh");
        Assert.True((int)mine!["underReview"]! >= 1);
    }

    private static IEnumerable<Guid> Ids(JsonNode claims) => claims.AsArray().Select(c => (Guid)c!["id"]!);

    private static async Task<decimal> ThaiUnassessed(HttpClient officer) =>
        (await officer.GetJson("/api/staff/liability")).AsArray()
            .Where(l => (string)l!["market"]! == "TH" && (string)l["currency"]! == "THB")
            .Sum(l => (decimal)l!["unassessed"]!);
}

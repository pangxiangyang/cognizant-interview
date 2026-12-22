using System.Net;
using System.Text.Json.Nodes;
using Claims.Api.Data;
using Claims.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Claims.Api.Tests;

[Collection(nameof(ApiCollection))]
public class QueuePagingTests(ApiFixture api)
{
    [Fact]
    public async Task Page_holds_no_more_than_the_limit_and_points_to_the_next()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        for (var i = 0; i < 3; i++) await mei.SubmitClaim();

        var page = await olivia.GetJson("/api/staff/queue?limit=2");

        Assert.Equal(2, page["claims"]!.AsArray().Count);
        Assert.Equal((Guid)page["claims"]![1]!["id"]!, (Guid)page["next"]!);
    }

    [Fact]
    public async Task Following_the_pages_shows_every_claim_once_oldest_first()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        Guid[] submitted = [await mei.SubmitClaim(), await mei.SubmitClaim(), await mei.SubmitClaim()];

        var ids = await olivia.WholeQueue(limit: 2);

        Assert.Equal(ids.Distinct(), ids);
        Assert.Equal(submitted, ids.TakeLast(3));
    }

    [Fact]
    public async Task Claims_submitted_at_the_same_moment_are_not_skipped()
    {
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var submitted = await SubmitAtTheSameMoment(3);

        var ids = await olivia.WholeQueue(limit: 1);

        Assert.All(submitted, id => Assert.Single(ids, id));
    }

    [Fact]
    public async Task Claim_picked_up_between_pages_does_not_make_the_next_page_skip_one()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        for (var i = 0; i < 3; i++) await mei.SubmitClaim();
        var before = await olivia.WholeQueue(limit: 100);
        var first = await olivia.GetJson("/api/staff/queue?limit=2");

        // Including the last claim on the page, which is the one the next page starts after
        await olivia.Post($"/api/staff/claims/{before[0]}/pick-up");
        await olivia.Post($"/api/staff/claims/{before[1]}/pick-up");
        var second = await olivia.GetJson($"/api/staff/queue?limit=2&after={first["next"]}");

        Assert.Equal(before[2], (Guid)second["claims"]![0]!["id"]!);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Limit_must_be_between_1_and_100(int limit)
    {
        var olivia = await api.LoginAsync(ApiFixture.Olivia);

        var response = await olivia.GetAsync($"/api/staff/queue?limit={limit}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Starting_after_an_unknown_claim_is_not_found()
    {
        var olivia = await api.LoginAsync(ApiFixture.Olivia);

        var response = await olivia.GetAsync($"/api/staff/queue?after={Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<List<Guid>> SubmitAtTheSameMoment(int count)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var policy = await db.Policies.FirstAsync();
        var now = DateTimeOffset.UtcNow;
        var claims = Enumerable.Range(0, count)
            .Select(_ => Claim.Submit(
                new NewClaim(policy.HolderId, policy.PolicyNumber, policy.Market, policy.Currency,
                    now.AddDays(-1), "Rear-ended at a junction", 6000m), now))
            .ToList();
        db.Claims.AddRange(claims);
        await db.SaveChangesAsync();
        return claims.Select(c => c.Id).ToList();
    }
}

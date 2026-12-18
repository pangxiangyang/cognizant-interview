using System.Net;
using System.Net.Http.Json;

namespace Claims.Api.Tests;

[Collection(nameof(ApiCollection))]
public class AccessTests(ApiFixture api)
{
    [Theory]
    [InlineData("mei", "wrong")]
    [InlineData("nobody", "Demo123!")]
    public async Task Bad_login_is_refused(string username, string password)
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new { username, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/my/claims")]
    [InlineData("/api/staff/queue")]
    public async Task Login_is_required(string url) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient().GetAsync(url)).StatusCode);

    [Theory]
    [InlineData("/api/staff/queue")]
    [InlineData("/api/staff/liability")]
    public async Task Claimant_cannot_use_staff_endpoints(string url)
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);

        Assert.Equal(HttpStatusCode.Forbidden, (await mei.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Officer_cannot_use_claimant_endpoints()
    {
        var olivia = await api.LoginAsync(ApiFixture.Olivia);

        Assert.Equal(HttpStatusCode.Forbidden, (await olivia.GetAsync("/api/my/claims")).StatusCode);
    }

    [Fact]
    public async Task Claimant_cannot_see_someone_elses_claim()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var arjun = await api.LoginAsync(ApiFixture.Arjun);
        var id = await mei.SubmitClaim();

        Assert.Equal(HttpStatusCode.NotFound, (await arjun.GetAsync($"/api/my/claims/{id}")).StatusCode);
    }

    [Fact]
    public async Task Claimant_cannot_claim_on_someone_elses_policy()
    {
        var arjun = await api.LoginAsync(ApiFixture.Arjun);

        await arjun.Post("/api/my/claims", Http.NewClaim("SG-MOTOR-1001"), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Claimant_is_never_shown_the_reserve()
    {
        var mei = await api.LoginAsync(ApiFixture.Mei);
        var olivia = await api.LoginAsync(ApiFixture.Olivia);
        var id = await mei.SubmitClaim();
        await olivia.Post($"/api/staff/claims/{id}/pick-up");
        await olivia.Put($"/api/staff/claims/{id}/reserve", new { amount = 5000 });

        var claim = await mei.GetJson($"/api/my/claims/{id}");

        Assert.False(claim.AsObject().ContainsKey("reserve"));
    }
}

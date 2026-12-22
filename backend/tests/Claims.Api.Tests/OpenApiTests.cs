using System.Text.Json.Nodes;

namespace Claims.Api.Tests;

[Collection(nameof(ApiCollection))]
public class OpenApiTests(ApiFixture api)
{
    [Fact]
    public async Task Every_endpoint_behind_login_lists_401_and_403()
    {
        var operations = (await Operations()).Where(o => o.Path != "/api/auth/login").ToList();

        Assert.NotEmpty(operations);
        Assert.All(operations, o =>
        {
            Assert.Contains("401", o.Responses);
            Assert.Contains("403", o.Responses);
        });
    }

    [Fact]
    public async Task Login_lists_a_refused_password() =>
        Assert.Contains("401", (await Operations()).Single(o => o.Path == "/api/auth/login").Responses);

    [Fact]
    public async Task Every_endpoint_that_takes_input_lists_400()
    {
        var operations = (await Operations()).Where(o => o.TakesInput).ToList();

        Assert.NotEmpty(operations);
        Assert.All(operations, o => Assert.Contains("400", o.Responses));
    }

    private sealed record Operation(string Path, string Method, bool TakesInput, IReadOnlyList<string> Responses);

    private async Task<List<Operation>> Operations()
    {
        var spec = await api.CreateClient().GetJson("/openapi/v1.json");
        return spec["paths"]!.AsObject()
            .SelectMany(path => path.Value!.AsObject().Select(method => new Operation(
                path.Key,
                method.Key,
                TakesInput: method.Value!["requestBody"] is not null || HasQuery(method.Value),
                method.Value["responses"]!.AsObject().Select(r => r.Key).ToList())))
            .ToList();
    }

    private static bool HasQuery(JsonNode operation) =>
        operation["parameters"]?.AsArray().Any(p => (string)p!["in"]! == "query") ?? false;
}

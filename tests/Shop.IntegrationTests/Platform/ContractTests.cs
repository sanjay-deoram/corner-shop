using System.Text.Json.Nodes;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Platform;

/// <summary>
/// contracts/openapi.json is the agreement between the API and the Angular app, whose TypeScript types
/// are generated from it. Changing the API without updating the file fails here, so the change becomes
/// visible in the pull request.
/// </summary>
public sealed class ContractTests(ShopApi api)
{
    [Fact]
    public async Task Api_matches_the_committed_contract()
    {
        using var client = api.CreateClient();
        var actual = JsonNode.Parse(await client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken))!.AsObject();
        actual.Remove("servers"); // depends on where the API is hosted

        // Set by `npm run contract:update`, which rewrites the committed file from the running API.
        if (Environment.GetEnvironmentVariable("UPDATE_CONTRACT_PATH") is { } path)
        {
            var json = actual.ToJsonString(new() { WriteIndented = true, NewLine = "\n" });
            await File.WriteAllTextAsync(path, json + "\n", TestContext.Current.CancellationToken);
            return;
        }

        var committed = JsonNode.Parse(await File.ReadAllTextAsync("openapi.json", TestContext.Current.CancellationToken));
        Assert.True(
            JsonNode.DeepEquals(committed, actual),
            "The API no longer matches contracts/openapi.json. If the change is intended, run `npm run contract:update` and commit the result.");
    }
}

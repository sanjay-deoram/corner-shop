using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Platform;

public sealed class StartupTests(ShopApi api)
{
    [Fact]
    public async Task Migrations_include_every_change_to_the_model()
    {
        await api.WithDbAsync(db =>
        {
            Assert.False(
                db.Database.HasPendingModelChanges(),
                "An entity changed without a migration. Run `dotnet ef migrations add <Name> --project src/api/Shop.Api --output-dir Data/Migrations`.");
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task Ready_when_the_database_is_reachable()
    {
        using var client = api.CreateClient();

        var response = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Alive_but_not_ready_when_the_database_is_down()
    {
        await using var app = StartWith(
            "Testing",
            ("Payments:Provider", "Sandbox"),
            ("ConnectionStrings:Shop", "Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=1"));
        using var client = app.CreateClient();

        var live = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
        var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }

    [Theory]
    [InlineData("Payments:Provider", "Sandbox")]
    [InlineData("Auth:RequireHttpsCookies", "false")]
    public async Task Refuses_to_start_in_production_with_test_settings(string setting, string value)
    {
        await using var app = StartWith("Production", ("Payments:BaseUrl", "https://payments.example.test"), (setting, value));

        var error = Assert.Throws<InvalidOperationException>(() => app.CreateClient());

        Assert.Contains("Production", error.Message, StringComparison.Ordinal);
    }

    private static WebApplicationFactory<Program> StartWith(string environment, params (string Key, string Value)[] settings) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.UseEnvironment(environment);
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });
}

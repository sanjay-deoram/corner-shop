using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shop.Api.Auth;
using Shop.Api.Catalog;
using Shop.Api.Data;
using Shop.Api.Payments;
using Shop.Domain.Catalog;
using Shop.Domain.Orders;
using Shop.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ShopApi))]

namespace Shop.IntegrationTests.Infrastructure;

/// <summary>
/// The real API running in memory against a real PostgreSQL in a throwaway container.
/// Only the payment provider is replaced, because it belongs to another company.
/// <para>
/// One instance is shared by every test. Tests stay independent by creating their own products and
/// shoppers, so nothing needs resetting and everything can run in parallel.
/// </para>
/// </summary>
public sealed class ShopApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    // Https, because the session cookie is marked Secure and would not be sent over http.
    public ShopApi() => ClientOptions.BaseAddress = new Uri("https://localhost");

    public FakePaymentGateway Payments { get; } = new();

    public string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        // The same migrations production runs, so a broken migration fails here first.
        await WithDbAsync(db => db.Database.MigrateAsync());
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Shop", ConnectionString);
        builder.UseSetting("Payments:Provider", "Sandbox");
        // Expected errors would flood the test output. Comment this out when you need the server's side of a failure.
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services => services.AddSingleton<IPaymentGateway>(Payments));
    }

    public async Task<Product> CreateProductAsync(
        decimal price = 10.00m, int stock = 100, string? name = null, Guid? id = null)
    {
        var product = new Product
        {
            Id = id ?? Guid.CreateVersion7(),
            Name = name ?? $"Product {Guid.NewGuid():N}",
            Category = "Test",
            Price = price,
            Stock = stock,
        };
        await WithDbAsync(async db =>
        {
            db.Products.Add(product);
            await db.SaveChangesAsync();
        });
        return product;
    }

    /// <summary>Registers a brand-new customer through the public API and returns their logged-in client.</summary>
    public async Task<HttpClient> CreateShopperAsync()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest($"shopper-{Guid.NewGuid():N}@example.test", "correct-horse-battery"),
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return client;
    }

    public async Task<int> StockOfAsync(Product product)
    {
        using var client = CreateClient();
        var current = await client.GetFromJsonAsync<ProductResponse>(
            $"/api/products/{product.Id}", TestContext.Current.CancellationToken);
        return current!.Stock;
    }

    public async Task<List<Order>> OrdersContainingAsync(Product product)
    {
        List<Order> orders = [];
        await WithDbAsync(async db => orders = await db.Orders.AsNoTracking()
            .Where(o => o.Lines.Any(l => l.ProductId == product.Id))
            .ToListAsync());
        return orders;
    }

    public async Task WithDbAsync(Func<ShopDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<ShopDbContext>());
    }
}

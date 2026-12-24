using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Domain.Catalog;
using Shop.Domain.Pricing;

namespace Shop.Api.Data;

/// <summary>Demo data for local development and disposable test environments. Never runs in production.</summary>
public static class DatabaseSeeder
{
    public static async Task MigrateAndSeedAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        await db.Database.MigrateAsync();

        if (!await db.Products.AnyAsync())
        {
            db.Products.AddRange(DemoProducts());
            db.Coupons.AddRange(DemoCoupons());
        }

        var adminEmail = app.Configuration["Seed:AdminEmail"];
        var adminPassword = app.Configuration["Seed:AdminPassword"];
        if (adminEmail is not null && adminPassword is not null && !await db.Users.AnyAsync(u => u.Email == adminEmail))
        {
            var admin = new User { Email = adminEmail, IsAdmin = true };
            admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, adminPassword);
            db.Users.Add(admin);
        }

        await db.SaveChangesAsync();
    }

    private static IEnumerable<Product> DemoProducts()
    {
        (string Name, string Category, decimal Price, int Stock)[] products =
        [
            ("Canvas Tote Bag", "Accessories", 18.00m, 120),
            ("Wool Beanie", "Accessories", 22.50m, 60),
            ("Leather Card Holder", "Accessories", 34.00m, 40),
            ("Everyday Backpack", "Accessories", 79.00m, 25),
            ("Pour-Over Coffee Kit", "Kitchen", 42.00m, 35),
            ("Stoneware Mug", "Kitchen", 14.50m, 200),
            ("Cast Iron Skillet", "Kitchen", 39.99m, 30),
            ("Chef's Knife", "Kitchen", 64.00m, 18),
            ("Linen Apron", "Kitchen", 28.00m, 45),
            ("Desk Lamp", "Home", 48.00m, 22),
            ("Soy Candle", "Home", 16.00m, 90),
            ("Cotton Throw Blanket", "Home", 55.00m, 28),
            ("Wall Clock", "Home", 31.00m, 0),
            ("Wireless Earbuds", "Electronics", 89.00m, 50),
            ("USB-C Charger 65W", "Electronics", 35.00m, 75),
            ("Bluetooth Speaker", "Electronics", 59.00m, 33),
        ];
        return products.Select(p => new Product { Name = p.Name, Category = p.Category, Price = p.Price, Stock = p.Stock });
    }

    private static Coupon[] DemoCoupons() =>
    [
        new() { Code = "SAVE10", Kind = CouponKind.Percentage, Value = 10m, MinimumSubtotal = 50m },
        new() { Code = "TAKE20", Kind = CouponKind.FixedAmount, Value = 20m },
        new() { Code = "SHIPFREE", Kind = CouponKind.FreeShipping },
        new()
        {
            Code = "SUMMER25",
            Kind = CouponKind.Percentage,
            Value = 25m,
            ExpiresAt = new DateTimeOffset(2025, 9, 1, 0, 0, 0, TimeSpan.Zero),
        },
    ];
}

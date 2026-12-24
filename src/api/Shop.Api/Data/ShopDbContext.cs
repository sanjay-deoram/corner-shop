using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Domain.Catalog;
using Shop.Domain.Orders;
using Shop.Domain.Pricing;

namespace Shop.Api.Data;

public sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public const string UniqueIdempotencyKeyIndex = "ux_orders_user_idempotency_key";
    public const string UniqueEmailIndex = "ux_users_email";

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(product =>
        {
            product.ToTable("products", table =>
            {
                // Last line of defence: even if the code is wrong, the database refuses to oversell.
                table.HasCheckConstraint("ck_products_stock_not_negative", "\"Stock\" >= 0");
                table.HasCheckConstraint("ck_products_price_not_negative", "\"Price\" >= 0");
            });
            product.Property(p => p.Id).ValueGeneratedNever();
            product.Property(p => p.Name).HasMaxLength(200);
            product.Property(p => p.Category).HasMaxLength(50);
            product.Property(p => p.Price).HasPrecision(10, 2);
            product.HasIndex(p => p.Category);
        });

        modelBuilder.Entity<Coupon>(coupon =>
        {
            coupon.ToTable("coupons");
            coupon.HasKey(c => c.Code);
            coupon.Property(c => c.Code).HasMaxLength(30);
            coupon.Property(c => c.Kind).HasConversion<string>().HasMaxLength(20);
            coupon.Property(c => c.Value).HasPrecision(10, 2);
            coupon.Property(c => c.MinimumSubtotal).HasPrecision(10, 2);
        });

        modelBuilder.Entity<User>(user =>
        {
            user.ToTable("users");
            user.Property(u => u.Id).ValueGeneratedNever();
            user.Property(u => u.Email).HasMaxLength(254);
            user.HasIndex(u => u.Email).IsUnique().HasDatabaseName(UniqueEmailIndex);
        });

        modelBuilder.Entity<Order>(order =>
        {
            order.ToTable("orders");
            order.Property(o => o.Id).ValueGeneratedNever();
            order.Property(o => o.IdempotencyKey).HasMaxLength(100);
            order.Property(o => o.RequestFingerprint).HasMaxLength(64);
            order.Property(o => o.Total).HasPrecision(12, 2);
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.PaymentReference).HasMaxLength(100);
            order.HasIndex(o => new { o.UserId, o.IdempotencyKey })
                .IsUnique()
                .HasDatabaseName(UniqueIdempotencyKeyIndex);
            order.HasOne<User>().WithMany().HasForeignKey(o => o.UserId);
            order.OwnsMany(o => o.Lines, line =>
            {
                line.ToTable("order_lines");
                line.WithOwner().HasForeignKey("OrderId");
                line.HasKey("OrderId", nameof(OrderLine.ProductId));
                line.Property(l => l.ProductName).HasMaxLength(200);
                line.Property(l => l.UnitPrice).HasPrecision(10, 2);
            });
        });
    }
}

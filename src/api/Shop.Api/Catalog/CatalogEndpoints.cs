using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Data;
using Shop.Domain.Catalog;

namespace Shop.Api.Catalog;

public sealed record ProductResponse(Guid Id, string Name, string Category, decimal Price, int Stock)
{
    public static ProductResponse From(Product p) => new(p.Id, p.Name, p.Category, p.Price, p.Stock);
}

public sealed record ProductPage(IReadOnlyList<ProductResponse> Items, int Page, int PageSize, int TotalItems);

public sealed record SaveProductRequest(
    [property: Required, StringLength(200)] string Name,
    [property: Required, StringLength(50)] string Category,
    [property: Range(0, 99_999.99)] decimal Price,
    [property: Range(0, 1_000_000)] int Stock);

public static class CatalogEndpoints
{
    public static void MapCatalog(this IEndpointRouteBuilder app)
    {
        var products = app.MapGroup("/api/products").WithTags("Catalog");
        products.MapGet("/", SearchAsync).Produces<ProductPage>().ProducesValidationProblem();
        products.MapGet("/{id:guid}", GetAsync).Produces<ProductResponse>().ProducesProblem(404);

        var admin = app.MapGroup("/api/admin/products").WithTags("Admin").RequireAuthorization(AuthEndpoints.AdminPolicy);
        admin.MapPost("/", CreateAsync).Produces<ProductResponse>(201).ProducesValidationProblem();
        admin.MapPut("/{id:guid}", UpdateAsync).Produces<ProductResponse>().ProducesProblem(404).ProducesValidationProblem();
    }

    private static async Task<IResult> SearchAsync(
        ShopDbContext db,
        CancellationToken ct,
        [StringLength(100)] string? search = null,
        [Range(1, 10_000)] int page = 1,
        [Range(1, 50)] int pageSize = 12)
    {
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => EF.Functions.ILike(p.Name, $"%{EscapeLike(search.Trim())}%", "\\"));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id) // Names are not unique. Without a tie-breaker, rows can jump between pages.
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductResponse(p.Id, p.Name, p.Category, p.Price, p.Stock))
            .ToListAsync(ct);

        return Results.Ok(new ProductPage(items, page, pageSize, total));
    }

    private static async Task<IResult> GetAsync(Guid id, ShopDbContext db, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
        return product is null ? NotFound() : Results.Ok(ProductResponse.From(product));
    }

    private static async Task<IResult> CreateAsync(SaveProductRequest request, ShopDbContext db, CancellationToken ct)
    {
        var product = new Product
        {
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Price = request.Price,
            Stock = request.Stock,
        };
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/products/{product.Id}", ProductResponse.From(product));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id, SaveProductRequest request, ShopDbContext db, CancellationToken ct)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (product is null)
        {
            return NotFound();
        }

        product.Name = request.Name.Trim();
        product.Category = request.Category.Trim();
        product.Price = request.Price;
        product.Stock = request.Stock;
        await db.SaveChangesAsync(ct);
        return Results.Ok(ProductResponse.From(product));
    }

    private static IResult NotFound() => ApiProblem.Create(404, "product_not_found", "This product does not exist.");

    // In a LIKE pattern, % and _ are wildcards. A customer searching for "100%" means the character.
    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}

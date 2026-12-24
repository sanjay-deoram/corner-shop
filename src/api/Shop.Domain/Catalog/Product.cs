namespace Shop.Domain.Catalog;

public sealed class Product
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public required string Category { get; set; }
    public required decimal Price { get; set; }
    public required int Stock { get; set; }
}

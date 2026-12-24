using System.ComponentModel.DataAnnotations;

namespace Shop.Api.Cart;

/// <summary>
/// Rejects carts that list the same product twice. Without this, ten lines of quantity 10
/// would walk straight past the per-product limit of 10.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class UniqueProductsAttribute : ValidationAttribute
{
    public UniqueProductsAttribute()
        : base("Each product may appear only once in a cart.")
    {
    }

    public override bool IsValid(object? value) =>
        value is not IReadOnlyList<CartItem> items || items.DistinctBy(i => i.ProductId).Count() == items.Count;
}

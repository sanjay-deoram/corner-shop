using System.Net;
using System.Net.Http.Json;
using Shop.Api.Catalog;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Catalog;

/// <summary>
/// Other tests add products to the same database at the same time, so every test here searches for
/// a unique word that only its own products contain.
/// </summary>
public sealed class ProductSearchTests(ShopApi api)
{
    private readonly string _word = $"w{Guid.NewGuid():N}";

    [Fact]
    public async Task Search_ignores_case_and_surrounding_spaces()
    {
        await api.CreateProductAsync(name: $"Blue {_word} Mug");

        var page = await SearchAsync($"  {_word.ToUpperInvariant()} ");

        Assert.Equal($"Blue {_word} Mug", Assert.Single(page.Items).Name);
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("\\")]
    public async Task Special_characters_are_searched_literally(string character)
    {
        await api.CreateProductAsync(name: $"{_word} 100{character} cotton");
        await api.CreateProductAsync(name: $"{_word} 100x cotton");

        var page = await SearchAsync($"{_word} 100{character}");

        Assert.Equal($"{_word} 100{character} cotton", Assert.Single(page.Items).Name);
    }

    [Fact]
    public async Task No_match_is_an_empty_page_not_an_error()
    {
        var page = await SearchAsync(_word);

        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalItems);
    }

    [Fact]
    public async Task Every_product_appears_exactly_once_across_pages_even_with_identical_names()
    {
        for (var i = 0; i < 7; i++)
        {
            await api.CreateProductAsync(name: _word);
        }

        var first = await SearchAsync(_word, page: 1, pageSize: 3);
        var second = await SearchAsync(_word, page: 2, pageSize: 3);
        var last = await SearchAsync(_word, page: 3, pageSize: 3);

        Assert.Equal((3, 3, 1), (first.Items.Count, second.Items.Count, last.Items.Count));
        Assert.Equal(7, first.TotalItems);
        Assert.Equal(7, first.Items.Concat(second.Items).Concat(last.Items).DistinctBy(p => p.Id).Count());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=51")]
    [InlineData("page=abc")]
    public async Task Invalid_paging_is_rejected(string query)
    {
        using var client = api.CreateClient();

        var response = await client.GetAsync($"/api/products?{query}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<ProductPage> SearchAsync(string text, int page = 1, int pageSize = 12)
    {
        using var client = api.CreateClient();
        var url = $"/api/products?search={Uri.EscapeDataString(text)}&page={page}&pageSize={pageSize}";
        return (await client.GetFromJsonAsync<ProductPage>(url, TestContext.Current.CancellationToken))!;
    }
}

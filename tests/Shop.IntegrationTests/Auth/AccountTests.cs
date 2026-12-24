using System.Net;
using System.Net.Http.Json;
using Shop.Api.Auth;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Auth;

public sealed class AccountTests(ShopApi api)
{
    private const string Password = "correct-horse-battery";

    [Fact]
    public async Task Registering_logs_the_customer_in()
    {
        using var client = api.CreateClient();
        var email = NewEmail();

        await RegisterAsync(client, email);

        var me = await client.GetFromJsonAsync<CurrentUser>("/api/auth/me", TestContext.Current.CancellationToken);
        Assert.Equal(email, me!.Email);
    }

    [Fact]
    public async Task Logging_out_ends_the_session()
    {
        var shopper = await api.CreateShopperAsync();
        // Prove there is a session first. Without this line the test also passes when login is broken.
        Assert.Equal(HttpStatusCode.OK, await StatusOfMeAsync(shopper));

        await shopper.PostAsync("/api/auth/logout", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMeAsync(shopper));
    }

    [Fact]
    public async Task Same_email_in_different_case_is_the_same_account()
    {
        using var client = api.CreateClient();
        var email = NewEmail();
        await RegisterAsync(client, email);

        var second = await RegisterAsync(client, email.ToUpperInvariant());

        await second.AssertProblemAsync(HttpStatusCode.Conflict, "email_taken");
    }

    [Fact]
    public async Task Login_does_not_reveal_whether_an_email_is_registered()
    {
        using var client = api.CreateClient();
        var email = NewEmail();
        await RegisterAsync(client, email);

        var wrongPassword = await LoginAsync(client, email, "not-the-password");
        var unknownEmail = await LoginAsync(client, NewEmail(), Password);

        await wrongPassword.AssertProblemAsync(HttpStatusCode.Unauthorized, "invalid_credentials");
        await unknownEmail.AssertProblemAsync(HttpStatusCode.Unauthorized, "invalid_credentials");
    }

    [Theory]
    [InlineData(11, HttpStatusCode.BadRequest)]
    [InlineData(12, HttpStatusCode.Created)]
    [InlineData(128, HttpStatusCode.Created)]
    [InlineData(129, HttpStatusCode.BadRequest)]
    public async Task Password_length_limits(int length, HttpStatusCode expected)
    {
        using var client = api.CreateClient();

        var response = await RegisterAsync(client, NewEmail(), new string('x', length));

        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task<HttpStatusCode> StatusOfMeAsync(HttpClient client) =>
        (await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken)).StatusCode;

    private static string NewEmail() => $"account-{Guid.NewGuid():N}@example.test";

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, password), TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), TestContext.Current.CancellationToken);
}

using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Cart;
using Shop.Api.Catalog;
using Shop.Api.Data;
using Shop.Api.Orders;
using Shop.Api.Payments;
using Shop.Domain.Pricing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ShopDbContext>((services, options) =>
    options.UseNpgsql(services.GetRequiredService<IConfiguration>().GetConnectionString("Shop")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PriceCalculator>();
builder.Services.AddScoped<QuoteService>();
builder.Services.AddScoped<CheckoutService>();
builder.AddPayments();

var requireHttpsCookies = builder.Configuration.GetValue("Auth:RequireHttpsCookies", true);
if (!requireHttpsCookies && builder.Environment.IsProduction())
{
    throw new InvalidOperationException("Auth:RequireHttpsCookies must be true in Production.");
}

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "shop_session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = requireHttpsCookies ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
    // This is an API: answer 401/403 instead of redirecting to a login page.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthEndpoints.AdminPolicy, policy => policy.RequireRole(AuthEndpoints.AdminPolicy));

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services.AddProblemDetails();
builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

var app = builder.Build();

if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    await app.MigrateAndSeedAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuth();
app.MapCatalog();
app.MapCart();
app.MapOrders();
app.MapOpenApi();

// Live: the process is up. Ready: it can serve customers, which needs the database.
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });

// Any other address is an Angular route, so serve the app. Unknown /api paths are excluded: a client
// that mistypes one must get a 404, not a page of HTML with status 200.
app.MapFallbackToFile("{*path:regex(^(?!api/).*$):nonfile}", "index.html");

await app.RunAsync();

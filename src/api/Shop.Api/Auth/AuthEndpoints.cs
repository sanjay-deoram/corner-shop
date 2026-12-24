using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;

namespace Shop.Api.Auth;

public sealed record RegisterRequest(
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: Required, StringLength(128, MinimumLength = 12)] string Password);

public sealed record LoginRequest([property: Required] string Email, [property: Required] string Password);

public sealed record CurrentUser(Guid Id, string Email);

public static class AuthEndpoints
{
    public const string AdminPolicy = "Admin";

    private static readonly PasswordHasher<User> Hasher = new();

    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");
        auth.MapPost("/register", RegisterAsync).Produces<CurrentUser>(201).ProducesProblem(409).ProducesValidationProblem();
        auth.MapPost("/login", LoginAsync).Produces<CurrentUser>().ProducesProblem(401).ProducesValidationProblem();
        auth.MapPost("/logout", (Delegate)LogoutAsync).Produces(204);
        auth.MapGet("/me", Me).RequireAuthorization().Produces<CurrentUser>().ProducesProblem(401);
    }

    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request, ShopDbContext db, HttpContext http, CancellationToken ct)
    {
        var user = new User { Email = Normalize(request.Email) };
        user.PasswordHash = Hasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation(ShopDbContext.UniqueEmailIndex))
        {
            return ApiProblem.Create(409, "email_taken", "An account with this email already exists.");
        }

        await SignInAsync(http, user);
        return Results.Created("/api/auth/me", new CurrentUser(user.Id, user.Email));
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, ShopDbContext db, HttpContext http, CancellationToken ct)
    {
        var email = Normalize(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null
            || Hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            // Same answer for "no such user" and "wrong password", so nobody can probe which emails exist.
            return ApiProblem.Create(401, "invalid_credentials", "Email or password is incorrect.");
        }

        await SignInAsync(http, user);
        return Results.Ok(new CurrentUser(user.Id, user.Email));
    }

    private static async Task<IResult> LogoutAsync(HttpContext http)
    {
        await http.SignOutAsync();
        return Results.NoContent();
    }

    private static IResult Me(ClaimsPrincipal principal) =>
        Results.Ok(new CurrentUser(principal.UserId(), principal.FindFirstValue(ClaimTypes.Email)!));

    private static Task SignInAsync(HttpContext http, User user)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
        ];
        if (user.IsAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, AdminPolicy));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return http.SignInAsync(new ClaimsPrincipal(identity));
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}

namespace Shop.Api.Auth;

public sealed class User
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Email { get; init; }
    public string PasswordHash { get; set; } = "";
    public bool IsAdmin { get; init; }
}

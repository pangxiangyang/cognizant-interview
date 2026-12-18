namespace Claims.Api.Auth;

public enum Role
{
    Claimant,
    Officer
}

public sealed class User
{
    public Guid Id { get; init; }
    public required string Username { get; init; }
    public required string DisplayName { get; init; }
    public Role Role { get; init; }
    public string PasswordHash { get; set; } = "";
}

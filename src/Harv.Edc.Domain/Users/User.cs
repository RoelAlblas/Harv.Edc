using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed class User : Entity
{
    public string Username { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private User() { }

    public User(string username, string email, string displayName)
    {
        Username = Required(username, "Username");
        Email = Required(email, "Email");
        DisplayName = Required(displayName, "Display name");
        IsActive = true;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Update(string username, string email, string displayName, bool isActive)
    {
        Username = Required(username, "Username");
        Email = Required(email, "Email");
        DisplayName = Required(displayName, "Display name");
        IsActive = isActive;
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}

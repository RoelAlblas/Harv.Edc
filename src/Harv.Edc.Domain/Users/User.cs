using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed class User : Entity
{
    public string Username { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string? PasswordHash { get; private set; }
    public DateTimeOffset? PasswordChangedAtUtc { get; private set; }
    public string? TwoFactorSecret { get; private set; }
    public bool TwoFactorEnabled { get; private set; }
    public int FailedAccessCount { get; private set; }
    public DateTimeOffset? LockoutEndUtc { get; private set; }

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

    public void SetPassword(string passwordHash)
    {
        PasswordHash = Required(passwordHash, "Password hash");
        PasswordChangedAtUtc = DateTimeOffset.UtcNow;
        ResetFailedAccess();
    }

    public void SetTwoFactorSecret(string secret)
    {
        TwoFactorSecret = Required(secret, "Two-factor secret");
        TwoFactorEnabled = false;
    }

    public void EnableTwoFactor()
    {
        if (string.IsNullOrEmpty(TwoFactorSecret))
            throw new DomainException("Two-factor secret is required before it can be enabled.");
        TwoFactorEnabled = true;
    }

    public void DisableTwoFactor()
    {
        TwoFactorEnabled = false;
        TwoFactorSecret = null;
    }

    public bool IsLockedOut(DateTimeOffset utcNow) => LockoutEndUtc is { } end && end > utcNow;

    public void RecordFailedAccess(int maxAttempts, TimeSpan lockoutDuration)
    {
        FailedAccessCount++;
        if (FailedAccessCount >= maxAttempts)
        {
            FailedAccessCount = 0;
            LockoutEndUtc = DateTimeOffset.UtcNow.Add(lockoutDuration);
        }
    }

    public void ResetFailedAccess()
    {
        FailedAccessCount = 0;
        LockoutEndUtc = null;
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}

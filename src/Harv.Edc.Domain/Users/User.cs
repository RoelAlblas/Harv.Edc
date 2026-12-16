using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed class User : AggregateRoot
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

    public User(string username, string email, string displayName, Guid? actorEmployeeId = null)
    {
        Username = Required(username, "Username");
        Email = Required(email, "Email");
        DisplayName = Required(displayName, "Display name");
        IsActive = true;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new UserCreated(Id, actorEmployeeId));
    }

    public void Update(string username, string email, string displayName, bool isActive, Guid? actorEmployeeId = null)
    {
        var previous = (Username, Email, DisplayName, IsActive);
        Username = Required(username, "Username");
        Email = Required(email, "Email");
        DisplayName = Required(displayName, "Display name");
        IsActive = isActive;
        if (previous != (Username, Email, DisplayName, IsActive))
            RaiseDomainEvent(new UserUpdated(Id, actorEmployeeId,
                Username, Email, DisplayName, IsActive,
                previous.Username, previous.Email, previous.DisplayName, previous.IsActive));
    }

    public void SetPassword(string passwordHash, Guid? actorEmployeeId = null)
    {
        PasswordHash = Required(passwordHash, "Password hash");
        PasswordChangedAtUtc = DateTimeOffset.UtcNow;
        ResetFailedAccess();
        RaiseDomainEvent(new UserPasswordChanged(Id, actorEmployeeId));
    }

    public void SetTwoFactorSecret(string secret, Guid? actorEmployeeId = null)
    {
        TwoFactorSecret = Required(secret, "Two-factor secret");
        TwoFactorEnabled = false;
        RaiseDomainEvent(new UserTwoFactorChanged(Id, actorEmployeeId, false));
    }

    public void EnableTwoFactor(Guid? actorEmployeeId = null)
    {
        if (string.IsNullOrEmpty(TwoFactorSecret))
            throw new DomainException("Two-factor secret is required before it can be enabled.");
        TwoFactorEnabled = true;
        RaiseDomainEvent(new UserTwoFactorChanged(Id, actorEmployeeId, true));
    }

    public void DisableTwoFactor(Guid? actorEmployeeId = null)
    {
        if (!TwoFactorEnabled && TwoFactorSecret is null)
            return;
        TwoFactorEnabled = false;
        TwoFactorSecret = null;
        RaiseDomainEvent(new UserTwoFactorChanged(Id, actorEmployeeId, false));
    }

    public bool IsLockedOut(DateTimeOffset utcNow) => LockoutEndUtc is { } end && end > utcNow;

    public void RecordFailedAccess(int maxAttempts, TimeSpan lockoutDuration)
    {
        FailedAccessCount++;
        RaiseDomainEvent(new UserAccessFailed(Id, null, FailedAccessCount));
        if (FailedAccessCount >= maxAttempts)
        {
            FailedAccessCount = 0;
            LockoutEndUtc = DateTimeOffset.UtcNow.Add(lockoutDuration);
            RaiseDomainEvent(new UserLockedOut(Id, null, LockoutEndUtc.Value));
        }
    }

    public void ResetFailedAccess()
    {
        FailedAccessCount = 0;
        LockoutEndUtc = null;
    }

    public void MarkDeleted(Guid? actorEmployeeId = null) =>
        RaiseDomainEvent(new UserDeleted(Id, actorEmployeeId, Username, Email));

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}

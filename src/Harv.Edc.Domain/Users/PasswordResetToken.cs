using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed class PasswordResetToken : Entity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? ConsumedAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private PasswordResetToken() { }

    public PasswordResetToken(Guid userId, string tokenHash, DateTimeOffset expiresAtUtc)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new DomainException("Token hash is required.");

        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Consume()
    {
        if (ConsumedAtUtc is not null)
            throw new DomainException("Password reset token has already been used.");

        ConsumedAtUtc = DateTimeOffset.UtcNow;
    }
}

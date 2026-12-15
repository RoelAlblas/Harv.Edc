using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed class TwoFactorChallenge : Entity
{
    public Guid UserId { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? ConsumedAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private TwoFactorChallenge() { }

    public TwoFactorChallenge(Guid userId, DateTimeOffset expiresAtUtc)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");

        UserId = userId;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Consume()
    {
        if (ConsumedAtUtc is not null)
            throw new DomainException("Two-factor challenge has already been used.");

        ConsumedAtUtc = DateTimeOffset.UtcNow;
    }
}

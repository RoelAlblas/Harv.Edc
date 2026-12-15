using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed class UserRecoveryCode : Entity
{
    public Guid UserId { get; private set; }
    public string CodeHash { get; private set; } = string.Empty;
    public DateTimeOffset? ConsumedAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private UserRecoveryCode() { }

    public UserRecoveryCode(Guid userId, string codeHash)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");
        if (string.IsNullOrWhiteSpace(codeHash))
            throw new DomainException("Code hash is required.");

        UserId = userId;
        CodeHash = codeHash;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Consume()
    {
        if (ConsumedAtUtc is not null)
            throw new DomainException("Recovery code has already been used.");

        ConsumedAtUtc = DateTimeOffset.UtcNow;
    }
}

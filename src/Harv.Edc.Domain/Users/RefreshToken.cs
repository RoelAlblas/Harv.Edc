using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed class RefreshToken : Entity
{
    public Guid UserId { get; private set; }
    public Guid FamilyId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public Guid? ReplacedById { get; private set; }

    public bool WasRotated => ReplacedById is not null;
    public bool IsRevoked => RevokedAtUtc is not null;

    private RefreshToken() { }

    public RefreshToken(Guid userId, Guid familyId, string tokenHash, DateTimeOffset expiresAtUtc)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");
        if (familyId == Guid.Empty)
            throw new DomainException("Family is required.");
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new DomainException("Token hash is required.");

        UserId = userId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Rotate(Guid replacementId)
    {
        if (RevokedAtUtc is not null)
            throw new DomainException("Refresh token has already been revoked.");

        ReplacedById = replacementId;
        RevokedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Revoke() => RevokedAtUtc ??= DateTimeOffset.UtcNow;
}

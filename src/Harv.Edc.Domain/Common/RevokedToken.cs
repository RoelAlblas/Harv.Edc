namespace Harv.Edc.Domain.Common;

public sealed class RevokedToken : Entity
{
    public string Jti { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private RevokedToken() { }

    public RevokedToken(string jti, DateTimeOffset expiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(jti))
            throw new DomainException("Token identifier is required.");

        Jti = jti.Trim();
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }
}

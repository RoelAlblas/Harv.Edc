namespace Harv.Edc.Application.Abstractions;

public interface ITokenDenylist
{
    Task RevokeAsync(string jti, DateTimeOffset expiresAtUtc, CancellationToken cancellationToken = default);
    Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default);
}

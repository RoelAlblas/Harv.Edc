namespace Harv.Edc.Application.Abstractions;

public sealed record RefreshGrant(string Token, DateTimeOffset ExpiresAtUtc);

public sealed record RefreshOutcome(AuthToken AccessToken, RefreshGrant Refresh);

public interface IRefreshTokenService
{
    Task<RefreshGrant> IssueAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<RefreshOutcome?> RefreshAsync(string rawToken, CancellationToken cancellationToken = default);

    Task RevokeAsync(string rawToken, CancellationToken cancellationToken = default);
}

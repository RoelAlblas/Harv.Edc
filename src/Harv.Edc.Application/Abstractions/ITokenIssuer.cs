namespace Harv.Edc.Application.Abstractions;

public interface ITokenIssuer
{
    Task<AuthToken> CreateTokenAsync(
        Guid userId,
        string username,
        string email,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions,
        CancellationToken cancellationToken = default);
}

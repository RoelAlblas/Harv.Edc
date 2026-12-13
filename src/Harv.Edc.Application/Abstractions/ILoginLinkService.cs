namespace Harv.Edc.Application.Abstractions;

public interface ILoginLinkService
{
    Task RequestAsync(string email, CancellationToken cancellationToken = default);
    Task<AuthToken?> ExchangeAsync(string token, CancellationToken cancellationToken = default);
}

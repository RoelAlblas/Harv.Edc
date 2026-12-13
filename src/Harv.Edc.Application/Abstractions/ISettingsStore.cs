namespace Harv.Edc.Application.Abstractions;

public interface ISettingsStore
{
    Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);
    Task SetAsync(string key, string value, CancellationToken cancellationToken = default);
    Task SetManyAsync(IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken = default);
}

public interface ICompanyNameProvider
{
    Task<string> GetAsync(CancellationToken cancellationToken = default);
}

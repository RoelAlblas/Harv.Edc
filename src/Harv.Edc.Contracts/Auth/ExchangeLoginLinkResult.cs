namespace Harv.Edc.Contracts;

public sealed record ExchangeLoginLinkResult(
    string Token,
    int ExpiresInSeconds,
    [property: System.Text.Json.Serialization.JsonIgnore] Guid UserId = default);

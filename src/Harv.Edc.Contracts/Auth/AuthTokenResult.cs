namespace Harv.Edc.Contracts;

public sealed record AuthTokenResult(string Token, int ExpiresInSeconds);

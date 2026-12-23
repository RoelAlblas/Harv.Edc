namespace Harv.Edc.Application.Abstractions;

public sealed record AuthToken(string Token, int ExpiresInSeconds, Guid UserId);

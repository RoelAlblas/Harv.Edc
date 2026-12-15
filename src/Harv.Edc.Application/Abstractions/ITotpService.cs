namespace Harv.Edc.Application.Abstractions;

public interface ITotpService
{
    string GenerateSecret();
    bool Validate(string secret, string code);
    string BuildUri(string secret, string issuer, string accountName);
}

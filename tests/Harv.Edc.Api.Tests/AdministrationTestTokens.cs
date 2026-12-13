using System.Text;
using Harv.Edc.Infrastructure.Auth;
using Microsoft.Extensions.Configuration;

namespace Harv.Edc.Api.Tests;

internal static class AdministrationTestTokens
{
    public static string Create(params string[] roles)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "test-only-key-not-for-production-1234567890",
            ["Jwt:Issuer"] = "test-issuer",
            ["Jwt:Audience"] = "test-audience"
        }).Build();
        return new JwtAuthenticator(configuration).CreateTokenAsync(Guid.NewGuid(), "test", "test@example.test", roles, Array.Empty<string>()).GetAwaiter().GetResult().Token;
    }

    public static string WithPayload(string payload)
    {
        static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return $"{Encode("{\"alg\":\"HS256\"}")}.{Encode(payload)}.{Encode("signature")}";
    }
}

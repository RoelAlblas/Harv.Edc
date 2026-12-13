using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Harv.Edc.Api.Tests;

public sealed class SecretConfigurationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public void Api_RejectsMissingOrShortSigningKeyAtStartup(string key)
    {
        using var root = new WebApplicationFactory<Program>();
        using var factory = root.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Jwt:Key"] = key }));
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Equal("Jwt:Key must be configured with at least 32 UTF-8 bytes.", exception.Message);
    }
}

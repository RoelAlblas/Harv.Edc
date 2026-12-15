using System.Net;

namespace Harv.Edc.Api.Tests;

public sealed class HealthCheckTests
{
    [Fact]
    public async Task HealthEndpoints_AreAnonymousAndHealthy()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();

        using var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);

        using var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }

    [Fact]
    public async Task Responses_CarrySecurityAndCorrelationHeaders()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/branding");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.False(string.IsNullOrWhiteSpace(response.Headers.GetValues("X-Correlation-Id").Single()));
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }
}

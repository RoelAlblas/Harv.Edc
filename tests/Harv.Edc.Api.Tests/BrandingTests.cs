using System.Net;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Email;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SendGrid;

namespace Harv.Edc.Api.Tests;

public sealed class BrandingTests
{
    [Theory]
    [InlineData("en", false)]
    [InlineData("nl", false)]
    [InlineData("en", true)]
    [InlineData("nl", true)]
    public async Task LoginEmails_UseConfiguredCompanyName(string language, bool knownUser)
    {
        const string company = "Example & Partners";
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Branding:CompanyName", company);
            builder.UseSetting("Branding:Email:Background", "#123456");
            builder.UseSetting("Branding:Email:LogoUrl", "https://example.test/logo.png");
        });
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);
        using var brandingResponse = await client.GetAsync("/api/branding");
        using var brandingJson = JsonDocument.Parse(await brandingResponse.Content.ReadAsStringAsync());
        Assert.Equal("#123456", brandingJson.RootElement.GetProperty("themeEmailBackground").GetString());
        if (knownUser)
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Users.Add(new User("branding", "branding@example.com", "Branding"));
            await db.SaveChangesAsync();
        }

        using var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "branding@example.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = Assert.Single(root.Email.Messages);
        Assert.Contains(company, message.Subject);
        Assert.Contains(HtmlEncoder.Default.Encode(company), message.HtmlBody);
        Assert.Contains("background-color:#123456", message.HtmlBody);
        Assert.Contains("https://example.test/logo.png", message.HtmlBody);
        Assert.DoesNotContain("Harv EDC", message.Subject);
        Assert.DoesNotContain("Harv EDC", message.HtmlBody);
        Assert.Contains(company, message.Body);
    }

    [Fact]
    public void EmailTemplates_EncodeCompanyNameAsText()
    {
        const string name = "<Example & Partners>";
        var encoded = HtmlEncoder.Default.Encode(name);
        var link = new Uri("https://example.test/login?token=test");

        var signIn = LoginEmailTemplate.SignIn(link, name);
        var noAccount = LoginEmailTemplate.NoAccount(name);

        Assert.Contains(encoded, signIn);
        Assert.Contains(encoded, noAccount);
        Assert.DoesNotContain(name, signIn);
        Assert.DoesNotContain(name, noAccount);
    }

    [Fact]
    public async Task SendGrid_UsesConfiguredSenderAddressAndCompanyName()
    {
        var transport = new CaptureHandler();
        using var http = new HttpClient(transport);
        var client = new SendGridClient(http, new SendGridClientOptions { ApiKey = "test-key" });
        var provider = new TestCompanyNameProvider();
        var service = new SendGridEmailService(client,
            Options.Create(new SendGridEmailOptions { ApiKey = "test-key", SenderAddress = "sender@example.test" }),
            provider);

        await service.SendAsync("recipient@example.test", "Subject", "Plain text", "<p>HTML</p>");

        using var message = JsonDocument.Parse(Assert.IsType<string>(transport.Body));
        var from = message.RootElement.GetProperty("from");
        Assert.Equal("sender@example.test", from.GetProperty("email").GetString());
        Assert.Equal("Example Company", from.GetProperty("name").GetString());
        var content = message.RootElement.GetProperty("content");
        Assert.Contains(content.EnumerateArray(), item => item.GetProperty("type").GetString() == "text/plain" && item.GetProperty("value").GetString() == "Plain text");
        Assert.Contains(content.EnumerateArray(), item => item.GetProperty("type").GetString() == "text/html" && item.GetProperty("value").GetString() == "<p>HTML</p>");

        provider.Name = "New Company";
        await service.SendAsync("recipient@example.test", "Subject", "Plain text", "<p>HTML</p>");
        using var updated = JsonDocument.Parse(Assert.IsType<string>(transport.Body));
        Assert.Equal("New Company", updated.RootElement.GetProperty("from").GetProperty("name").GetString());
    }

    private sealed class TestCompanyNameProvider : ICompanyNameProvider
    {
        public string Name { get; set; } = "Example Company";
        public Task<string> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(Name);
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        }
    }
}

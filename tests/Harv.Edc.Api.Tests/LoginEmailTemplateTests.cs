using System.Text.Encodings.Web;
using Harv.Edc.Infrastructure.Email;

namespace Harv.Edc.Api.Tests;

public sealed class LoginEmailTemplateTests
{
    [Fact]
    public void SignIn_EncodesTheEntireUrlInHtmlAndKeepsTheToken()
    {
        var uri = new Uri("https://example.test/login?next=one&token=abc123");

        var html = LoginEmailTemplate.SignIn(uri, "Harv EDC");

        var encoded = HtmlEncoder.Default.Encode(uri.AbsoluteUri);
        Assert.Contains($"href=\"{encoded}\"", html);
        Assert.Contains("&amp;token=abc123", html);
        Assert.Contains("15 minutes", html);
        Assert.DoesNotContain("href=\"https://example.test/login?next=one&token=", html);
    }
}

using Harv.Edc.Application.Abstractions;

namespace Harv.Edc.Api.Features.Auth;

public static class RefreshSessionCookies
{
    public const string CookieName = "edc_refresh";

    private static CookieOptions Options(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.None,
        Path = "/api/auth",
        Expires = expires
    };

    public static void Set(HttpResponse response, RefreshGrant grant) =>
        response.Cookies.Append(CookieName, grant.Token, Options(grant.ExpiresAtUtc));

    public static void Clear(HttpResponse response) => response.Cookies.Delete(CookieName, Options());
}

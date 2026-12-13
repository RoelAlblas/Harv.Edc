using Harv.Edc.Contracts.Settings;

namespace Harv.Edc.Infrastructure.Email;

public sealed class EmailThemeOptions
{
    public string Background { get; set; } = "#001735";
    public string Panel { get; set; } = "#002547";
    public string Border { get; set; } = "#176a95";
    public string Text { get; set; } = "#ffffff";
    public string Accent { get; set; } = "#70dcff";
    public string ButtonBackground { get; set; } = "#075c92";
    public string ButtonBorder { get; set; } = "#5cccf2";
    public string ButtonText { get; set; } = "#ffffff";
    public string Link { get; set; } = "#a7eaff";
    public string? LogoUrl { get; set; }

    public bool IsValid() =>
        new[] { Background, Panel, Border, Text, Accent, ButtonBackground, ButtonBorder, ButtonText, Link }
            .All(ThemeColor.IsValid) &&
        (string.IsNullOrEmpty(LogoUrl) ||
            (Uri.TryCreate(LogoUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
             string.IsNullOrEmpty(uri.UserInfo)));
}

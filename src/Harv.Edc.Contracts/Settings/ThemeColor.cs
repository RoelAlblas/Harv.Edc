using System.Text.RegularExpressions;

namespace Harv.Edc.Contracts.Settings;

public static class ThemeColor
{
    public static bool IsValid(string? color)
    {
        const string channel = @"(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])";
        const string alpha = @"(?:0(?:\.[0-9]+)?|1(?:\.0+)?|\.[0-9]+)";
        return color is not null && color.Length <= 100 && Regex.IsMatch(color,
            $@"\A(?:#[0-9a-fA-F]{{6}}|rgb\([ \t]*{channel}[ \t]*,[ \t]*{channel}[ \t]*,[ \t]*{channel}[ \t]*\)|rgba\([ \t]*{channel}[ \t]*,[ \t]*{channel}[ \t]*,[ \t]*{channel}[ \t]*,[ \t]*{alpha}[ \t]*\))\z");
    }
}

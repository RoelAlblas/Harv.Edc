using System.Security.Claims;
using System.Text.Json;

namespace Harv.Edc.Clients.Blazor.Authentication;

internal static class JwtRoles
{
    public static (bool IsAdmin, HashSet<string> Permissions) Parse(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 3 || parts.Any(string.IsNullOrEmpty))
            throw new FormatException("Invalid JWT structure.");

        using var header = JsonDocument.Parse(Decode(parts[0]));
        using var payload = JsonDocument.Parse(Decode(parts[1]));
        _ = Decode(parts[2]);
        if (header.RootElement.ValueKind != JsonValueKind.Object || payload.RootElement.ValueKind != JsonValueKind.Object)
            throw new FormatException("Invalid JWT structure.");

        var found = false;
        var isAdmin = false;
        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var claim in payload.RootElement.EnumerateObject())
        {
            if (claim.Name == ClaimTypes.Role)
            {
                if (found) throw new FormatException("Duplicate JWT role claim.");
                found = true;
                if (claim.Value.ValueKind == JsonValueKind.String)
                    isAdmin = IsAdmin(claim.Value);
                else if (claim.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var role in claim.Value.EnumerateArray())
                        isAdmin |= IsAdmin(role);
                }
                else throw new FormatException("Invalid JWT role claim.");
            }
            else if (claim.Name == "permission")
            {
                if (claim.Value.ValueKind == JsonValueKind.String)
                    permissions.Add(claim.Value.GetString()!);
                else if (claim.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var permission in claim.Value.EnumerateArray())
                        if (permission.ValueKind == JsonValueKind.String)
                            permissions.Add(permission.GetString()!);
                }
                else throw new FormatException("Invalid JWT permission claim.");
            }
        }
        return (isAdmin, permissions);
    }

    public static bool IsAdministrator(string token) => Parse(token).IsAdmin;

    public static HashSet<string> GetPermissions(string token) => Parse(token).Permissions;

    private static bool IsAdmin(JsonElement role)
    {
        if (role.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(role.GetString()))
            throw new FormatException("Invalid JWT role claim.");
        return string.Equals(role.GetString(), "admin", StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] Decode(string value)
    {
        if (value.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_') || value.Length % 4 == 1)
            throw new FormatException("Invalid JWT encoding.");
        var base64 = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight((base64.Length + 3) / 4 * 4, '='));
    }
}

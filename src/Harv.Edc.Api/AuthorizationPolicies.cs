using System.Security.Claims;

namespace Harv.Edc.Api;

public static class AuthorizationPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string SelfService = "SelfService";

    public static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
    {
        userId = Guid.Empty;
        var subjects = principal.FindAll(ClaimTypes.NameIdentifier).ToArray();
        return subjects.Length == 1 && Guid.TryParse(subjects[0].Value, out userId) && userId != Guid.Empty;
    }
}

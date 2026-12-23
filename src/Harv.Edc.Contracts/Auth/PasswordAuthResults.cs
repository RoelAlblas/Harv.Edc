namespace Harv.Edc.Contracts;

public sealed record AuthMethodsResult(bool LoginLink, bool Password, bool TwoFactor);

public sealed record PasswordSignInResult(
    bool RequiresTwoFactor,
    Guid? ChallengeId,
    string? Token,
    int ExpiresInSeconds,
    [property: System.Text.Json.Serialization.JsonIgnore] Guid UserId = default);

public sealed record RequestPasswordResetResult;

public sealed record ResetPasswordResult(
    string? Token,
    int ExpiresInSeconds,
    [property: System.Text.Json.Serialization.JsonIgnore] Guid UserId = default);

public sealed record ChangePasswordResult;

public sealed record TwoFactorSetupResult(string Secret, string OtpAuthUri);

public sealed record TwoFactorConfirmResult(IReadOnlyList<string> RecoveryCodes);

public sealed record DisableTwoFactorResult;

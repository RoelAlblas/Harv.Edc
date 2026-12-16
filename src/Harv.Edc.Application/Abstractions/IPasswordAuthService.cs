namespace Harv.Edc.Application.Abstractions;

public enum PasswordSignInStatus
{
    Success,
    RequiresTwoFactor,
    InvalidCredentials,
    LockedOut,
    MethodNotAllowed
}

public sealed record PasswordSignInOutcome(PasswordSignInStatus Status, Guid? ChallengeId, AuthToken? Token);

public sealed record TwoFactorSetupOutcome(string Secret, string OtpAuthUri);

public sealed record TwoFactorConfirmOutcome(IReadOnlyList<string> RecoveryCodes);

public interface IPasswordAuthService
{
    Task<PasswordSignInOutcome> SignInAsync(string usernameOrEmail, string password, CancellationToken cancellationToken = default);
    Task<AuthToken?> CompleteTwoFactorAsync(Guid challengeId, string code, CancellationToken cancellationToken = default);
    Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken = default);
    Task<bool> ChangePasswordAsync(Guid userId, string? currentPassword, string newPassword, CancellationToken cancellationToken = default);
    Task<TwoFactorSetupOutcome?> BeginTwoFactorSetupAsync(Guid userId, string password, CancellationToken cancellationToken = default);
    Task<TwoFactorConfirmOutcome?> ConfirmTwoFactorSetupAsync(Guid userId, string code, CancellationToken cancellationToken = default);
    Task<bool> DisableTwoFactorAsync(Guid userId, string code, string password, CancellationToken cancellationToken = default);
}

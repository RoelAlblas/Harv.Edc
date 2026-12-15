# ADR-046: Multiple Authentication Methods (Login Link, Password, TOTP 2FA)

## Context

Authentication was originally passwordless only: `LoginLinkService` emails a
one-time link that is exchanged for a JWT (`docs/login-setup.md`). Customers
asked for conventional username/password sign-in and for username + password +
two-factor authentication (TOTP, RFC 6238, compatible with Bitwarden, Google
Authenticator, Microsoft Authenticator, etc.).

The methods had to be selectable per installation, not per user, because the
organization's security policy decides which methods are acceptable.

## Decision

Three authentication methods exist, controlled by **cumulative global toggles**
in Settings (`AuthMethodLoginLink`, `AuthMethodPassword`, `AuthMethodTwoFactor`
in `ISettingsStore`):

- Password sign-in requires the login-link method to also be enabled.
- Two-factor sign-in requires all three methods enabled.
- Disabling cascades upward; the cascade is enforced server-side in
  `UpdateAuthMethodsHandler`, so clients cannot create inconsistent states.

Passwords are stored as PBKDF2-SHA256 hashes (`Pbkdf2PasswordHasher`, 210k
iterations) and must satisfy `PasswordPolicy` in Contracts (shared with the
client). Accounts lock out after 5 failed attempts for 15 minutes
(`User.RecordFailedAccess`).

TOTP is implemented in-house (`TotpService`) with a ±1 step window; secrets are
stored per user after a confirmation step that issues 10 single-use recovery
codes (`UserRecoveryCode`, SHA-256-hashed). Enrollment happens under
`/account` via an `otpauth://` QR code.

Password reset reuses the existing e-mail pipeline: a SHA-256-hashed, 15-minute
`PasswordResetToken` is mailed via `LoginEmailTemplate.PasswordReset`.

## Consequences

- Enabling a weaker method (login link) while 2FA is on does not weaken
  accounts that enrolled a TOTP secret — those users always complete 2FA after
  password sign-in. However, users who never set a password can still use the
  login link; organizations wanting strictly 2FA must enforce enrollment
  procedurally.
- TOTP secrets and recovery codes are stored server-side; a database breach
  exposes them, which is the accepted trade-off for self-hosting without an
  external identity provider.
- Account lockout is per-account, not per-IP; rate limiting on the auth
  endpoints (`login-link`, `token-exchange`) provides the second layer.
- No external auth dependency was added; `TotpService` is ~100 lines and
  testable.

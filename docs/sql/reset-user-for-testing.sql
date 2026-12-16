/*
  Reset a user to the "unactivated" state so the account-activation and
  sign-in flows can be tested again.
  Run against the company database after taking a backup.
  Idempotent: safe to run more than once.
  Afterwards: request a new activation email (Administration → user details
  → Resend activation email, or simply request a sign-in link — the sealed
  account receives an activation email instead).
  Note: already issued JWTs stay valid until they expire; revoke them via
  sign-out or delete matching jti values from dbo.RevokedTokens.
*/
SET XACT_ABORT ON;

DECLARE @Email nvarchar(320) = N'roelalblas@gmail.com'; -- CHANGE

DECLARE @UserId uniqueidentifier;

BEGIN TRANSACTION;

SELECT @UserId = Id FROM dbo.Users WHERE Email = @Email;
IF @UserId IS NULL
BEGIN
	RAISERROR(N'No user found for the given email.', 16, 1);
	ROLLBACK TRANSACTION;
	RETURN;
END

UPDATE dbo.Users
SET PasswordHash        = NULL,
    PasswordChangedAtUtc = NULL,
    TwoFactorSecret     = NULL,
    TwoFactorEnabled    = 0,
    FailedAccessCount   = 0,
    LockoutEndUtc       = NULL,
    IsActive            = 1
WHERE Id = @UserId;

DELETE dbo.UserRecoveryCodes   WHERE UserId = @UserId;
DELETE dbo.PasswordResetTokens WHERE UserId = @UserId;
DELETE dbo.LoginLinkTokens     WHERE UserId = @UserId;
DELETE dbo.TwoFactorChallenges WHERE UserId = @UserId;

COMMIT TRANSACTION;

PRINT N'User ' + @Email + N' reset: no password, no 2FA, no lockout, no tokens.';

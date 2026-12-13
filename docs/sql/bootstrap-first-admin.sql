/*
  Bootstrap the first administrator for ONE company database.
  Run after the EF migrations are applied and after taking a backup.
  Idempotent: safe to run more than once.
  Afterwards: request a new login link and sign in again (roles are issued at sign-in).
*/
SET XACT_ABORT ON;

DECLARE @Email       nvarchar(320) = N'admin@example.com'; -- CHANGE
DECLARE @Username    nvarchar(100) = N'admin';             -- CHANGE
DECLARE @DisplayName nvarchar(200) = N'Administrator';     -- CHANGE

DECLARE @Now    datetimeoffset = SYSUTCDATETIME();
DECLARE @RoleId uniqueidentifier;
DECLARE @UserId uniqueidentifier;

BEGIN TRANSACTION;

SELECT @RoleId = Id FROM dbo.Roles WHERE Name = N'admin';
IF @RoleId IS NULL
BEGIN
	SET @RoleId = NEWID();
	INSERT dbo.Roles (Id, Name, Description, IsSystemRole, CreatedAtUtc)
	VALUES (@RoleId, N'admin', N'Administrators', 1, @Now);
END

SELECT @UserId = Id FROM dbo.Users WHERE Email = @Email;
IF @UserId IS NULL
BEGIN
	SET @UserId = NEWID();
	INSERT dbo.Users (Id, Username, Email, DisplayName, IsActive, CreatedAtUtc)
	VALUES (@UserId, @Username, @Email, @DisplayName, 1, @Now);
END
ELSE
	UPDATE dbo.Users SET IsActive = 1 WHERE Id = @UserId;

IF NOT EXISTS (SELECT 1 FROM dbo.UserRoles WHERE UserId = @UserId AND RoleId = @RoleId)
	INSERT dbo.UserRoles (Id, UserId, RoleId, AssignedAtUtc)
	VALUES (NEWID(), @UserId, @RoleId, @Now);

COMMIT TRANSACTION;

SELECT u.Email, u.IsActive, r.Name AS Role
FROM dbo.Users u
JOIN dbo.UserRoles ur ON ur.UserId = u.Id
JOIN dbo.Roles r ON r.Id = ur.RoleId
WHERE u.Id = @UserId;

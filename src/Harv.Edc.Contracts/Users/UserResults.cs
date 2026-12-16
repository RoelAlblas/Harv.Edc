namespace Harv.Edc.Contracts;

public sealed record CreateUserResult(Guid Id, string Username, string Email, string DisplayName, bool IsActive, DateTimeOffset CreatedAtUtc, bool ActivationEmailSent = false);
public sealed record DeleteUserResult(Guid Id);
public sealed record GetUserResult(Guid Id, string Username, string Email, string DisplayName, bool IsActive, DateTimeOffset CreatedAtUtc, Guid? EmployeeId, bool HasPassword, bool TwoFactorEnabled);
public sealed record ListUsersResult(IReadOnlyList<ListUsersResult.Item> Users, int TotalCount, int Page, int PageSize)
{
    public sealed record Item(Guid Id, string Username, string Email, string DisplayName, bool IsActive, DateTimeOffset CreatedAtUtc);
}
public sealed record UpdateUserResult(Guid Id, string Username, string Email, string DisplayName, bool IsActive, DateTimeOffset CreatedAtUtc);
public sealed record ResendUserActivationResult(Guid Id);

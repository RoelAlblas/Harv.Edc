namespace Harv.Edc.Contracts;

public sealed record CreatePermissionResult(Guid Id, string Key, string Description, DateTimeOffset CreatedAtUtc);
public sealed record CreateRoleResult(Guid Id, string Name, string Description, bool IsSystemRole, DateTimeOffset CreatedAtUtc);
public sealed record CreateRolePermissionResult(Guid Id, Guid RoleId, Guid PermissionId, DateTimeOffset GrantedAtUtc);
public sealed record CreateUserRoleResult(Guid Id, Guid UserId, Guid RoleId, DateTimeOffset AssignedAtUtc);
public sealed record DeletePermissionResult(Guid Id);
public sealed record DeleteRoleResult(Guid Id);
public sealed record DeleteRolePermissionResult(Guid Id);
public sealed record DeleteUserRoleResult(Guid Id);
public sealed record GetPermissionResult(Guid Id, string Key, string Description, DateTimeOffset CreatedAtUtc);
public sealed record GetRoleResult(Guid Id, string Name, string Description, bool IsSystemRole, DateTimeOffset CreatedAtUtc);
public sealed record GetRolePermissionResult(Guid Id, Guid RoleId, Guid PermissionId, DateTimeOffset GrantedAtUtc);
public sealed record GetUserRoleResult(Guid Id, Guid UserId, Guid RoleId, DateTimeOffset AssignedAtUtc);
public sealed record ListPermissionsResult(IReadOnlyList<ListPermissionsResult.Item> Permissions, int TotalCount, int Page, int PageSize)
{
    public sealed record Item(Guid Id, string Key, string Description, DateTimeOffset CreatedAtUtc);
}
public sealed record ListRolePermissionsResult(IReadOnlyList<ListRolePermissionsResult.Item> RolePermissions, int TotalCount, int Page, int PageSize)
{
    public sealed record Item(Guid Id, Guid RoleId, Guid PermissionId, DateTimeOffset GrantedAtUtc);
}
public sealed record ListRolesResult(IReadOnlyList<ListRolesResult.Item> Roles, int TotalCount, int Page, int PageSize)
{
    public sealed record Item(Guid Id, string Name, string Description, bool IsSystemRole, DateTimeOffset CreatedAtUtc);
}
public sealed record ListUserRolesResult(IReadOnlyList<ListUserRolesResult.Item> UserRoles, int TotalCount, int Page, int PageSize)
{
    public sealed record Item(Guid Id, Guid UserId, Guid RoleId, DateTimeOffset AssignedAtUtc);
}
public sealed record UpdatePermissionResult(Guid Id, string Key, string Description, DateTimeOffset CreatedAtUtc);
public sealed record UpdateRoleResult(Guid Id, string Name, string Description, bool IsSystemRole, DateTimeOffset CreatedAtUtc);
public sealed record UpdateRolePermissionResult(Guid Id, Guid RoleId, Guid PermissionId, DateTimeOffset GrantedAtUtc);
public sealed record UpdateUserRoleResult(Guid Id, Guid UserId, Guid RoleId, DateTimeOffset AssignedAtUtc);

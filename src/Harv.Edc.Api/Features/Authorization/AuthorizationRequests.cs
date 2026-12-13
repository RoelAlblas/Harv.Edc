using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Authorization;

namespace Harv.Edc.Api.Features.Authorization;

public sealed record CreateRoleRequest(
    [property: NonBlank(ErrorMessage = "Role name is required.")] string? Name,
    [property: NonBlank(ErrorMessage = "Role description is required.")] string? Description,
    bool IsSystemRole);

public sealed record UpdateRoleRequest(
    [property: NonBlank(ErrorMessage = "Role name is required.")] string? Name,
    [property: NonBlank(ErrorMessage = "Role description is required.")] string? Description,
    bool IsSystemRole);

public sealed record CreatePermissionRequest(
    [property: NonBlank(ErrorMessage = "Permission key is required.")] string? Key,
    [property: NonBlank(ErrorMessage = "Permission description is required.")] string? Description);

public sealed record UpdatePermissionRequest(
    [property: NonBlank(ErrorMessage = "Permission key is required.")] string? Key,
    [property: NonBlank(ErrorMessage = "Permission description is required.")] string? Description);

public sealed record RolePermissionRequest(Guid RoleId, Guid PermissionId);
public sealed record UpdateRolePermissionRequest(Guid RoleId, Guid PermissionId);
public sealed record CreateUserRoleRequest(Guid UserId, Guid RoleId);
public sealed record UpdateUserRoleRequest(Guid UserId, Guid RoleId);

public static class AuthorizationRequestMapper
{
    public static CreateRoleInput ToInput(this CreateRoleRequest request) =>
        new(request.Name!, request.Description!, request.IsSystemRole);

    public static UpdateRoleInput ToInput(this UpdateRoleRequest request, Guid id) =>
        new(id, request.Name!, request.Description!, request.IsSystemRole);

    public static CreatePermissionInput ToInput(this CreatePermissionRequest request) =>
        new(request.Key!, request.Description!);

    public static UpdatePermissionInput ToInput(this UpdatePermissionRequest request, Guid id) =>
        new(id, request.Key!, request.Description!);

    public static CreateRolePermissionInput ToCreateRolePermissionInput(this RolePermissionRequest request) =>
        new(request.RoleId, request.PermissionId);

    public static UpdateRolePermissionInput ToUpdateRolePermissionInput(this UpdateRolePermissionRequest request, Guid id) =>
        new(id, request.RoleId, request.PermissionId);

    public static CreateUserRoleInput ToCreateUserRoleInput(this CreateUserRoleRequest request) =>
        new(request.UserId, request.RoleId);

    public static UpdateUserRoleInput ToUpdateUserRoleInput(this UpdateUserRoleRequest request, Guid id) =>
        new(id, request.UserId, request.RoleId);
}
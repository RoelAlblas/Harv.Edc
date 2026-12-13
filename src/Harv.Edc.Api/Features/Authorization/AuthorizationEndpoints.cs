using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Authorization;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Authorization;

public static class AuthorizationEndpoints
{
    public static void Map(
        RouteGroupBuilder roles,
        RouteGroupBuilder permissions,
        RouteGroupBuilder rolePermissions,
        RouteGroupBuilder userRoles)
    {
        MapRoles(roles);
        MapPermissions(permissions);
        MapRolePermissions(rolePermissions);
        MapUserRoles(userRoles);
    }

    private static void MapRoles(RouteGroupBuilder group)
    {
        group.MapPost("/", CreateRole);
        group.MapGet("/", ListRoles);
        group.MapGet("/{id:guid}", GetRole);
        group.MapPut("/{id:guid}", UpdateRole);
        group.MapDelete("/{id:guid}", DeleteRole);
    }

    private static void MapPermissions(RouteGroupBuilder group)
    {
        group.MapPost("/", CreatePermission);
        group.MapGet("/", ListPermissions);
        group.MapGet("/{id:guid}", GetPermission);
        group.MapPut("/{id:guid}", UpdatePermission);
        group.MapDelete("/{id:guid}", DeletePermission);
    }

    private static void MapRolePermissions(RouteGroupBuilder group)
    {
        group.MapPost("/", CreateRolePermission);
        group.MapGet("/", ListRolePermissions);
        group.MapGet("/{id:guid}", GetRolePermission);
        group.MapPut("/{id:guid}", UpdateRolePermission);
        group.MapDelete("/{id:guid}", DeleteRolePermission);
    }

    private static void MapUserRoles(RouteGroupBuilder group)
    {
        group.MapPost("/", CreateUserRole);
        group.MapGet("/", ListUserRoles);
        group.MapGet("/{id:guid}", GetUserRole);
        group.MapPut("/{id:guid}", UpdateUserRole);
        group.MapDelete("/{id:guid}", DeleteUserRole);
    }

    private static async Task<Results<Created<CreateRoleResult>, ProblemHttpResult>> CreateRole(
        [FromBody] CreateRoleRequest request,
        IRequestHandler<CreateRoleInput, Result<CreateRoleResult>> handler,
        CancellationToken cancellationToken)
        => (await handler.HandleAsync(request.ToInput(), cancellationToken))
            .ToCreatedAt(result => $"/api/roles/{result.Id}");

    private static async Task<Results<Ok<ListRolesResult>, ProblemHttpResult>> ListRoles(
        IRequestHandler<ListRolesInput, Result<ListRolesResult>> handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PagingDefaults.PageSize,
        string? search = null,
        string? sortBy = null,
        bool descending = false) =>
        (await handler.HandleAsync(new ListRolesInput(page, pageSize, search, sortBy, descending), cancellationToken)).ToOk();

    private static async Task<Results<Ok<GetRoleResult>, ProblemHttpResult>> GetRole(
        Guid id,
        IRequestHandler<GetRoleInput, Result<GetRoleResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetRoleInput(id), cancellationToken)).ToOk();

    private static async Task<Results<Ok<UpdateRoleResult>, ProblemHttpResult>> UpdateRole(
        Guid id,
        [FromBody] UpdateRoleRequest request,
        IRequestHandler<UpdateRoleInput, Result<UpdateRoleResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToInput(id), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteRole(
        Guid id,
        IRequestHandler<DeleteRoleInput, Result<DeleteRoleResult>> handler,
        CancellationToken cancellationToken)
        => (await handler.HandleAsync(new DeleteRoleInput(id), cancellationToken)).ToNoContent();

    private static async Task<Results<Created<CreatePermissionResult>, ProblemHttpResult>> CreatePermission(
        [FromBody] CreatePermissionRequest request,
        IRequestHandler<CreatePermissionInput, Result<CreatePermissionResult>> handler,
        CancellationToken cancellationToken)
        => (await handler.HandleAsync(request.ToInput(), cancellationToken))
            .ToCreatedAt(result => $"/api/permissions/{result.Id}");

    private static async Task<Results<Ok<ListPermissionsResult>, ProblemHttpResult>> ListPermissions(
        IRequestHandler<ListPermissionsInput, Result<ListPermissionsResult>> handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PagingDefaults.PageSize,
        string? search = null,
        string? sortBy = null,
        bool descending = false) =>
        (await handler.HandleAsync(new ListPermissionsInput(page, pageSize, search, sortBy, descending), cancellationToken)).ToOk();

    private static async Task<Results<Ok<GetPermissionResult>, ProblemHttpResult>> GetPermission(
        Guid id,
        IRequestHandler<GetPermissionInput, Result<GetPermissionResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetPermissionInput(id), cancellationToken)).ToOk();

    private static async Task<Results<Ok<UpdatePermissionResult>, ProblemHttpResult>> UpdatePermission(
        Guid id,
        [FromBody] UpdatePermissionRequest request,
        IRequestHandler<UpdatePermissionInput, Result<UpdatePermissionResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToInput(id), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeletePermission(
        Guid id,
        IRequestHandler<DeletePermissionInput, Result<DeletePermissionResult>> handler,
        CancellationToken cancellationToken)
        => (await handler.HandleAsync(new DeletePermissionInput(id), cancellationToken)).ToNoContent();

    private static async Task<Results<Created<CreateRolePermissionResult>, ProblemHttpResult>> CreateRolePermission(
        [FromBody] RolePermissionRequest request,
        IRequestHandler<CreateRolePermissionInput, Result<CreateRolePermissionResult>> handler,
        CancellationToken cancellationToken)
        => (await handler.HandleAsync(request.ToCreateRolePermissionInput(), cancellationToken))
            .ToCreatedAt(result => $"/api/role-permissions/{result.Id}");

    private static async Task<Results<Ok<ListRolePermissionsResult>, ProblemHttpResult>> ListRolePermissions(
        IRequestHandler<ListRolePermissionsInput, Result<ListRolePermissionsResult>> handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PagingDefaults.PageSize) =>
        (await handler.HandleAsync(new ListRolePermissionsInput(page, pageSize), cancellationToken)).ToOk();

    private static async Task<Results<Ok<GetRolePermissionResult>, ProblemHttpResult>> GetRolePermission(
        Guid id,
        IRequestHandler<GetRolePermissionInput, Result<GetRolePermissionResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetRolePermissionInput(id), cancellationToken)).ToOk();

    private static async Task<Results<Ok<UpdateRolePermissionResult>, ProblemHttpResult>> UpdateRolePermission(
        Guid id,
        [FromBody] UpdateRolePermissionRequest request,
        IRequestHandler<UpdateRolePermissionInput, Result<UpdateRolePermissionResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToUpdateRolePermissionInput(id), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteRolePermission(
        Guid id,
        IRequestHandler<DeleteRolePermissionInput, Result<DeleteRolePermissionResult>> handler,
        CancellationToken cancellationToken)
        => (await handler.HandleAsync(new DeleteRolePermissionInput(id), cancellationToken)).ToNoContent();

    private static async Task<Results<Created<CreateUserRoleResult>, ProblemHttpResult>> CreateUserRole(
        [FromBody] CreateUserRoleRequest request,
        IRequestHandler<CreateUserRoleInput, Result<CreateUserRoleResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToCreateUserRoleInput(), cancellationToken))
            .ToCreatedAt(result => $"/api/user-roles/{result.Id}");

    private static async Task<Results<Ok<ListUserRolesResult>, ProblemHttpResult>> ListUserRoles(
        IRequestHandler<ListUserRolesInput, Result<ListUserRolesResult>> handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PagingDefaults.PageSize) =>
        (await handler.HandleAsync(new ListUserRolesInput(page, pageSize), cancellationToken)).ToOk();

    private static async Task<Results<Ok<GetUserRoleResult>, ProblemHttpResult>> GetUserRole(
        Guid id,
        IRequestHandler<GetUserRoleInput, Result<GetUserRoleResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetUserRoleInput(id), cancellationToken)).ToOk();

    private static async Task<Results<Ok<UpdateUserRoleResult>, ProblemHttpResult>> UpdateUserRole(
        Guid id,
        [FromBody] UpdateUserRoleRequest request,
        IRequestHandler<UpdateUserRoleInput, Result<UpdateUserRoleResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToUpdateUserRoleInput(id), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteUserRole(
        Guid id,
        IRequestHandler<DeleteUserRoleInput, Result<DeleteUserRoleResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteUserRoleInput(id), cancellationToken)).ToNoContent();
}

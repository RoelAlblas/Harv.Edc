using System.Security.Claims;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Users;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Users;

public static class UserEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Create);
        group.MapGet("/", List);
        group.MapGet("/{id:guid}", Get);
        group.MapPut("/{id:guid}", Update);
        group.MapDelete("/{id:guid}", Delete);
        group.MapPost("/{id:guid}/activation", ResendActivation)
            .WithSummary("Send a new account-activation email")
            .RequireRateLimiting("login-link");
    }

    public static void MapSelfService(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/users/me", GetCurrentUser)
            .WithTags("Users")
            .RequireAuthorization(AuthorizationPolicies.SelfService);

    private static async Task<IResult> GetCurrentUser(
        ClaimsPrincipal principal,
        IRequestHandler<GetUserInput, Result<GetUserResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(new GetUserInput(userId), cancellationToken)).ToOk();
    }

    private static async Task<Results<Created<CreateUserResult>, ProblemHttpResult>> Create(
        [FromBody] CreateUserRequest request,
        IRequestHandler<CreateUserInput, Result<CreateUserResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToInput(), cancellationToken)).ToCreatedAt(result => $"/api/users/{result.Id}");

    private static async Task<Results<Ok<ListUsersResult>, ProblemHttpResult>> List(
        IRequestHandler<ListUsersInput, Result<ListUsersResult>> handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PagingDefaults.PageSize,
        string? search = null,
        string? sortBy = null,
        bool descending = false) =>
        (await handler.HandleAsync(new ListUsersInput(page, pageSize, search, sortBy, descending), cancellationToken)).ToOk();

    private static async Task<Results<Ok<GetUserResult>, ProblemHttpResult>> Get(
        Guid id,
        IRequestHandler<GetUserInput, Result<GetUserResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetUserInput(id), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> Delete(
        Guid id,
        IRequestHandler<DeleteUserInput, Result<DeleteUserResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteUserInput(id), cancellationToken)).ToNoContent();

    private static async Task<Results<Ok<UpdateUserResult>, ProblemHttpResult>> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        IRequestHandler<UpdateUserInput, Result<UpdateUserResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToInput(id), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> ResendActivation(
        Guid id,
        IRequestHandler<ResendUserActivationInput, Result<ResendUserActivationResult>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ResendUserActivationInput(id), cancellationToken);
        return result switch
        {
            Result<ResendUserActivationResult>.Success => TypedResults.NoContent(),
            Result<ResendUserActivationResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }
}

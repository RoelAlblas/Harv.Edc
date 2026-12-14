using System.Security.Claims;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Projects;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Projects;

public static class ProjectEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Create).RequireAuthorization("projects.create");
        group.MapGet("/", List).RequireAuthorization("projects.view");
        group.MapGet("/{id:guid}", Get).RequireAuthorization("projects.view");
        group.MapPatch("/{id:guid}", Patch).RequireAuthorization("projects.update");
        group.MapDelete("/{id:guid}", Delete).RequireAuthorization("projects.delete");
    }

    private static async Task<IResult> Create(
        [FromBody] CreateProjectRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<CreateProjectInput, Result<CreateProjectResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(request.ToCreateInput(userId), cancellationToken)).ToCreated();
    }

    private static async Task<Results<Ok<ListProjectsResult>, ProblemHttpResult>> List(
        [FromQuery] string? projectNumber,
        [FromQuery] Guid? ownerId,
        IRequestHandler<ListProjectsInput, Result<ListProjectsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListProjectsInput(projectNumber, ownerId), cancellationToken)).ToOk();

    private static async Task<Results<Ok<GetProjectResult>, ProblemHttpResult>> Get(
        Guid id,
        IRequestHandler<GetProjectInput, Result<GetProjectResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetProjectInput(id), cancellationToken)).ToOk();

    private static async Task<Results<Ok<PatchProjectResult>, ProblemHttpResult>> Patch(
        Guid id,
        [FromBody] ProjectPatchRequest request,
        IRequestHandler<PatchProjectInput, Result<PatchProjectResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToPatchInput(id), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> Delete(
        Guid id,
        IRequestHandler<DeleteProjectInput, Result<DeleteProjectResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteProjectInput(id), cancellationToken)).ToNoContent();
}

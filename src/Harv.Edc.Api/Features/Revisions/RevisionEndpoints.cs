using System.Security.Claims;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Revisions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Revisions;

public static class RevisionEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Create).RequireAuthorization("documents.create");
        group.MapGet("/", List).RequireAuthorization("documents.view");
        group.MapGet("/{id:guid}", Get).RequireAuthorization("documents.view");
        group.MapPatch("/{id:guid}", Patch).RequireAuthorization("documents.update");
        group.MapDelete("/{id:guid}", Delete).RequireAuthorization("documents.delete");
        group.MapPost("/{id:guid}/release", Release).RequireAuthorization("documents.update");
        group.MapPost("/{id:guid}/obsolete", Obsolete).RequireAuthorization("documents.update");
        group.MapPost("/{id:guid}/archive", Archive).RequireAuthorization("documents.update");
        group.MapPost("/{id:guid}/cancel", Cancel).RequireAuthorization("documents.update");
    }

    private static async Task<IResult> Create(
        [FromBody] CreateRevisionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<CreateRevisionInput, Result<RevisionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(request.ToInput(userId), cancellationToken)).ToCreatedAt(result => $"/api/revisions/{result.Id}");
    }

    private static async Task<Results<Ok<ListRevisionsResult>, ProblemHttpResult>> List(
        [FromQuery] Guid? documentId,
        [FromQuery] Guid? ownerId,
        IRequestHandler<ListRevisionsInput, Result<ListRevisionsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListRevisionsInput(documentId, ownerId), cancellationToken)).ToOk();

    private static async Task<Results<Ok<RevisionResult>, ProblemHttpResult>> Get(
        Guid id,
        IRequestHandler<GetRevisionInput, Result<RevisionResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetRevisionInput(id), cancellationToken)).ToOk();

    private static async Task<IResult> Patch(
        Guid id,
        [FromBody] PatchRevisionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<PatchRevisionInput, Result<RevisionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(request.ToInput(id, userId), cancellationToken)).ToOk();
    }

    private static async Task<IResult> Release(
        Guid id,
        [FromBody] RevisionTransitionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<ReleaseRevisionInput, Result<RevisionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new ReleaseRevisionInput(id, request.Reason, userId, request.EffectiveDate), cancellationToken)).ToOk();
    }

    private static async Task<IResult> Obsolete(
        Guid id,
        [FromBody] RevisionTransitionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<ObsoleteRevisionInput, Result<RevisionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new ObsoleteRevisionInput(id, request.Reason, userId), cancellationToken)).ToOk();
    }

    private static async Task<IResult> Archive(
        Guid id,
        [FromBody] RevisionTransitionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<ArchiveRevisionInput, Result<RevisionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new ArchiveRevisionInput(id, request.Reason, userId), cancellationToken)).ToOk();
    }

    private static async Task<IResult> Cancel(
        Guid id,
        [FromBody] RevisionTransitionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<CancelRevisionInput, Result<RevisionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new CancelRevisionInput(id, request.Reason, userId), cancellationToken)).ToOk();
    }

    private static async Task<IResult> Delete(
        Guid id,
        ClaimsPrincipal principal,
        IRequestHandler<DeleteRevisionInput, Result<DeleteRevisionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new DeleteRevisionInput(id, userId), cancellationToken)).ToNoContent();
    }
}

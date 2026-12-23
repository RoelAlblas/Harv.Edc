using System.Security.Claims;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Documents;

public static class DocumentEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Create).RequireAuthorization("documents.create");
        group.MapGet("/", List).RequireAuthorization("documents.view");
        group.MapGet("/classifications", Classifications).RequireAuthorization("documents.view");
        group.MapGet("/{id:guid}", Get).RequireAuthorization("documents.view");
        group.MapPost("/{id:guid}/withdraw", Withdraw).RequireAuthorization("documents.update");
        group.MapPost("/{id:guid}/reactivate", Reactivate).RequireAuthorization("documents.update");
        group.MapPatch("/{id:guid}", Patch).RequireAuthorization("documents.update");
        group.MapDelete("/{id:guid}", Delete).RequireAuthorization("documents.delete");
    }

    private static async Task<IResult> Create(
        [FromBody] CreateDocumentRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<CreateDocumentInput, Result<Harv.Edc.Contracts.Documents.CreateDocumentResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(request.ToCreateInput(userId), cancellationToken)).ToCreated();
    }

    private static async Task<Results<Ok<Harv.Edc.Contracts.Documents.ListDocumentsResult>, ProblemHttpResult>> List(
        IRequestHandler<ListDocumentsInput, Result<Harv.Edc.Contracts.Documents.ListDocumentsResult>> handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PagingDefaults.PageSize,
        string? search = null,
        string? sortBy = null,
        bool descending = false,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? ownerId = null,
        [FromQuery] Guid? approvalRouteId = null) =>
        (await handler.HandleAsync(new ListDocumentsInput(page, pageSize, search, sortBy, descending, projectId, ownerId, approvalRouteId), cancellationToken)).ToOk();

    private static async Task<Results<Ok<Harv.Edc.Contracts.Documents.DocumentResult>, ProblemHttpResult>> Get(
        Guid id,
        IRequestHandler<GetDocumentInput, Result<Harv.Edc.Contracts.Documents.DocumentResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetDocumentInput(id), cancellationToken)).ToOk();

    private static async Task<IResult> Patch(
        Guid id,
        [FromBody] DocumentPatchRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<PatchDocumentInput, Result<Harv.Edc.Contracts.Documents.DocumentResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(request.ToPatchInput(id, userId), cancellationToken)).ToOk();
    }

    private static Ok<IReadOnlyList<string>> Classifications() =>
        TypedResults.Ok<IReadOnlyList<string>>(DocumentClassifications.All);

    private static async Task<IResult> Withdraw(
        Guid id,
        [FromBody] DocumentStatusTransitionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<WithdrawDocumentInput, Result<Harv.Edc.Contracts.Documents.DocumentResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new WithdrawDocumentInput(id, request.Reason, userId), cancellationToken)).ToOk();
    }

    private static async Task<IResult> Reactivate(
        Guid id,
        [FromBody] DocumentStatusTransitionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<ReactivateDocumentInput, Result<Harv.Edc.Contracts.Documents.DocumentResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new ReactivateDocumentInput(id, request.Reason, userId), cancellationToken)).ToOk();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Delete(
        Guid id,
        IRequestHandler<DeleteDocumentInput, Result<DeleteDocumentResult>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteDocumentInput(id), cancellationToken);
        return result.ToNoContent();
    }
}

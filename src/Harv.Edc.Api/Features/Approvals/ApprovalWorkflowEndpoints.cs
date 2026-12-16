using System.Security.Claims;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Approvals;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Common;
using Harv.Edc.Contracts.Approvals;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Approvals;

public static class ApprovalWorkflowEndpoints
{
    public static void Map(RouteGroupBuilder documents)
    {
        var workflows = documents.MapGroup("/{documentId:guid}/revisions/{revisionId:guid}/approval-workflows")
            .WithTags("Approval workflows");

        workflows.MapPost("/", Start).RequireAuthorization("reviews.manage");
        workflows.MapGet("/", List).RequireAuthorization("reviews.view");
    }

    private static async Task<IResult> Start(
        Guid documentId,
        Guid revisionId,
        [FromBody] StartApprovalWorkflowRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<StartApprovalWorkflowInput, Result<ApprovalWorkflowResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(request.ToInput(documentId, revisionId, userId), cancellationToken)).ToCreated();
    }

    private static async Task<IResult> List(
        Guid documentId,
        Guid revisionId,
        IRequestHandler<ListApprovalWorkflowsInput, Result<ListApprovalWorkflowsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListApprovalWorkflowsInput(SubjectType.Revision, revisionId, documentId), cancellationToken)).ToOk();
}

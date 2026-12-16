using System.Security.Claims;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Reviews;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Common;
using Harv.Edc.Contracts.Reviews;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Reviews;

public static class ReviewEndpoints
{
    public static void Map(RouteGroupBuilder documents)
    {
        var reviews = documents.MapGroup("/{documentId:guid}/revisions/{revisionId:guid}/reviews")
            .WithTags("Reviews");

        reviews.MapPost("/", Start).RequireAuthorization("reviews.manage");
        reviews.MapGet("/", List).RequireAuthorization("reviews.view");
        reviews.MapPost("/{reviewId:guid}/comments", AddComment).RequireAuthorization("reviews.manage");
        reviews.MapPatch("/{reviewId:guid}/comments/{commentId:guid}", CloseComment).RequireAuthorization("reviews.manage");
        reviews.MapPost("/{reviewId:guid}/decision", SubmitDecision).RequireAuthorization("reviews.manage");
    }

    private static async Task<IResult> Start(
        Guid documentId,
        Guid revisionId,
        [FromBody] StartReviewRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<StartReviewInput, Result<ReviewResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(request.ToInput(documentId, revisionId, userId), cancellationToken)).ToCreated();
    }

    private static async Task<IResult> List(
        Guid documentId,
        Guid revisionId,
        IRequestHandler<ListReviewsInput, Result<ListReviewsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListReviewsInput(SubjectType.Revision, revisionId, documentId), cancellationToken)).ToOk();

    private static async Task<IResult> AddComment(
        Guid documentId,
        Guid revisionId,
        Guid reviewId,
        [FromBody] AddReviewCommentRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<AddReviewCommentInput, Result<ReviewCommentResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(request.ToInput(documentId, revisionId, reviewId, userId), cancellationToken)).ToCreated();
    }

    private static async Task<IResult> CloseComment(
        Guid documentId,
        Guid revisionId,
        Guid reviewId,
        Guid commentId,
        [FromBody] CloseReviewCommentRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<CloseReviewCommentInput, Result<ReviewCommentResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(request.ToInput(documentId, revisionId, reviewId, commentId, userId), cancellationToken)).ToOk();
    }

    private static async Task<IResult> SubmitDecision(
        Guid documentId,
        Guid revisionId,
        Guid reviewId,
        [FromBody] SubmitReviewDecisionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<SubmitReviewDecisionInput, Result<ReviewResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(request.ToInput(documentId, revisionId, reviewId, userId), cancellationToken)).ToOk();
    }
}

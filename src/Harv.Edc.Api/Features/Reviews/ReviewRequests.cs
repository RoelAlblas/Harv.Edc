using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Reviews;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Api.Features.Reviews;

public sealed record StartReviewRequest(IReadOnlyList<Guid> ReviewerEmployeeIds)
{
    public StartReviewInput ToInput(Guid documentId, Guid revisionId, Guid actorUserId) =>
        new(documentId, revisionId, ReviewerEmployeeIds, actorUserId);
}

public sealed record AddReviewCommentRequest([property: NonBlank] string Text)
{
    public AddReviewCommentInput ToInput(Guid documentId, Guid revisionId, Guid reviewId, Guid actorUserId) =>
        new(documentId, revisionId, reviewId, Text, actorUserId);
}

public sealed record CloseReviewCommentRequest(ReviewCommentStatus Status)
{
    public CloseReviewCommentInput ToInput(Guid documentId, Guid revisionId, Guid reviewId, Guid commentId, Guid actorUserId) =>
        new(documentId, revisionId, reviewId, commentId, Status, actorUserId);
}

public sealed record SubmitReviewDecisionRequest(ReviewDecision Decision)
{
    public SubmitReviewDecisionInput ToInput(Guid documentId, Guid revisionId, Guid reviewId, Guid actorUserId) =>
        new(documentId, revisionId, reviewId, Decision, actorUserId);
}

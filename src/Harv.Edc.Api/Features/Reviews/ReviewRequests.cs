using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Reviews;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Api.Features.Reviews;

public sealed record StartReviewRequest(IReadOnlyList<Guid> ReviewerEmployeeIds, DateTimeOffset? DueDate = null)
{
    public StartReviewInput ToInput(Guid documentId, Guid revisionId, Guid actorUserId) =>
        new(SubjectType.Revision, revisionId, documentId, ReviewerEmployeeIds, actorUserId, DueDate);
}

public sealed record AddReviewCommentRequest([property: NonBlank] string Text, string? Anchor = null, Guid? ParentCommentId = null)
{
    public AddReviewCommentInput ToInput(Guid documentId, Guid revisionId, Guid reviewId, Guid actorUserId) =>
        new(documentId, revisionId, reviewId, Text, actorUserId, Anchor, ParentCommentId);
}

public sealed record CloseReviewCommentRequest(ReviewCommentStatus Status)
{
    public CloseReviewCommentInput ToInput(Guid documentId, Guid revisionId, Guid reviewId, Guid commentId, Guid actorUserId) =>
        new(documentId, revisionId, reviewId, commentId, Status, actorUserId);
}

public sealed record SubmitReviewDecisionRequest(ReviewDecision Decision, string? Reason = null)
{
    public SubmitReviewDecisionInput ToInput(Guid documentId, Guid revisionId, Guid reviewId, Guid actorUserId) =>
        new(documentId, revisionId, reviewId, Decision, actorUserId, Reason);
}

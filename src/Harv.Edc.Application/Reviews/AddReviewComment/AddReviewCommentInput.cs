using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed record AddReviewCommentInput(
    Guid DocumentId,
    Guid RevisionId,
    Guid ReviewId,
    string Text,
    Guid ActorUserId,
    string? Anchor = null,
    Guid? ParentCommentId = null) : IRequest<Result<ReviewCommentResult>>;

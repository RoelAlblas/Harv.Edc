using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed record CloseReviewCommentInput(
    Guid DocumentId,
    Guid RevisionId,
    Guid ReviewId,
    Guid CommentId,
    ReviewCommentStatus Status,
    Guid ActorUserId) : IRequest<Result<ReviewCommentResult>>;

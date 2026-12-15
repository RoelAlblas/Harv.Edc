using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed record StartReviewInput(
    Guid DocumentId,
    Guid RevisionId,
    IReadOnlyList<Guid> ReviewerEmployeeIds,
    Guid ActorUserId,
    DateTimeOffset? DueDate = null) : IRequest<Result<ReviewResult>>;

using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed record SubmitReviewDecisionInput(
    Guid DocumentId,
    Guid RevisionId,
    Guid ReviewId,
    ReviewDecision Decision,
    Guid ActorUserId,
    string? Reason = null) : IRequest<Result<ReviewResult>>;

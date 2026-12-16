using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Reviews;

public sealed record StartReviewInput(
    SubjectType SubjectType,
    Guid SubjectId,
    Guid? ParentId,
    IReadOnlyList<Guid> ReviewerEmployeeIds,
    Guid ActorUserId,
    DateTimeOffset? DueDate = null) : IRequest<Result<ReviewResult>>;

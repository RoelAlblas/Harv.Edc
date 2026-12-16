using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Reviews;

public sealed record ListReviewsInput(SubjectType SubjectType, Guid SubjectId, Guid? ParentId) : IRequest<Result<ListReviewsResult>>;

using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed record ListReviewsInput(Guid DocumentId, Guid RevisionId) : IRequest<Result<ListReviewsResult>>;

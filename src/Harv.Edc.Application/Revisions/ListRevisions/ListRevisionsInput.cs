using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;

namespace Harv.Edc.Application.Revisions;

public sealed record ListRevisionsInput(Guid? DocumentId, Guid? OwnerId) : IRequest<Result<ListRevisionsResult>>;

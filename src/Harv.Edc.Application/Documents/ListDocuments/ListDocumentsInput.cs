using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;

namespace Harv.Edc.Application.Documents;

public sealed record ListDocumentsInput(Guid? ProjectId = null, Guid? OwnerId = null) : IRequest<Result<ListDocumentsResult>>;

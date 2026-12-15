using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;

namespace Harv.Edc.Application.Documents;

public sealed record CreateDocumentInput(string DocumentNumber, string Title, string Classification, Guid ProjectId, Guid? OwnerId, Guid ActorUserId, string? Origin = null)
    : IRequest<Result<CreateDocumentResult>>;

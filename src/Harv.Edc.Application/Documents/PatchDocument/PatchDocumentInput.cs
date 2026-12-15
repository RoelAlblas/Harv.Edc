using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;

namespace Harv.Edc.Application.Documents;

public sealed record PatchDocumentInput(
    Guid Id,
    string? DocumentNumber,
    string? Title,
    string? Classification,
    Guid? ProjectId = null,
    Guid? OwnerId = null,
    Guid? ActorUserId = null) : IRequest<Result<DocumentResult>>;

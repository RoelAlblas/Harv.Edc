using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;

namespace Harv.Edc.Application.Documents;

public sealed record ReactivateDocumentInput(Guid Id, string? Reason, Guid ActorUserId) : IRequest<Result<DocumentResult>>;

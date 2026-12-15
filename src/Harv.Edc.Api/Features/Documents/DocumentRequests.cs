using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Documents;

namespace Harv.Edc.Api.Features.Documents;

public sealed record CreateDocumentRequest(
    [property: NonBlank] string DocumentNumber,
    [property: NonBlank] string Title,
    [property: NonBlank] string Classification,
    Guid ProjectId,
    Guid? OwnerId = null,
    string? Origin = null)
{
    public CreateDocumentInput ToCreateInput(Guid actorUserId) =>
        new(DocumentNumber, Title, Classification, ProjectId, OwnerId, actorUserId, Origin);
}

public sealed record DocumentStatusTransitionRequest(string? Reason = null);

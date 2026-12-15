using Harv.Edc.Application.Documents;

namespace Harv.Edc.Api.Features.Documents;

public sealed record DocumentPatchRequest(
    string? DocumentNumber,
    string? Title,
    string? Classification,
    Guid? ProjectId = null,
    Guid? OwnerId = null)
{
    public PatchDocumentInput ToPatchInput(Guid id, Guid? actorUserId = null) =>
        new(id, DocumentNumber, Title, Classification, ProjectId, OwnerId, actorUserId);
}

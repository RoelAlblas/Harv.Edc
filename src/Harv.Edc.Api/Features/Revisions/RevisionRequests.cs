using Harv.Edc.Application.Revisions;

namespace Harv.Edc.Api.Features.Revisions;

public sealed record CreateRevisionRequest(Guid DocumentId, string RevisionNumber, string FileReference)
{
    public CreateRevisionInput ToInput() => new(DocumentId, RevisionNumber, FileReference);
}

public sealed record PatchRevisionRequest(string? RevisionNumber, string? FileReference, string? Metadata)
{
    public PatchRevisionInput ToInput(Guid id, Guid actorUserId) => new(id, RevisionNumber, FileReference, Metadata, actorUserId);
}

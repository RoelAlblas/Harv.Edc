using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Revisions;

namespace Harv.Edc.Api.Features.Revisions;

public sealed record CreateRevisionRequest(Guid DocumentId, string RevisionNumber, string FileReference, Guid? OwnerId, string? ChangeReason = null)
{
    public CreateRevisionInput ToInput(Guid actorUserId) => new(DocumentId, RevisionNumber, FileReference, OwnerId, actorUserId, ChangeReason);
}

public sealed record PatchRevisionRequest(string? RevisionNumber, string? FileReference, string? Metadata, Guid? OwnerId, string? ChangeReason = null)
{
    public PatchRevisionInput ToInput(Guid id, Guid actorUserId) => new(id, RevisionNumber, FileReference, Metadata, OwnerId, actorUserId, ChangeReason);
}

public sealed record RevisionTransitionRequest(
    [property: NonBlank(ErrorMessage = "A reason is required.")] string Reason,
    DateTimeOffset? EffectiveDate = null);

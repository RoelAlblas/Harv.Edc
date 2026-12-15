using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Documents;

namespace Harv.Edc.Application.Revisions;

internal static class RevisionResultMapper
{
    public static RevisionResult Map(Revision revision, ControlledDocument document, string? ownerDisplayName) =>
        new(revision.Id,
            document.Id,
            document.DocumentNumber,
            document.Title,
            document.OwnerId,
            revision.RevisionNumber,
            revision.Status.ToString(),
            revision.FileReference,
            revision.Metadata,
            revision.ChangeReason,
            revision.CancelledReason,
            revision.CreatedDate,
            revision.ReleasedDate,
            revision.EffectiveDate,
            revision.ArchivedDate,
            revision.ObsoletedDate,
            revision.ReplacesRevisionId,
            revision.OwnerId,
            ownerDisplayName);
}

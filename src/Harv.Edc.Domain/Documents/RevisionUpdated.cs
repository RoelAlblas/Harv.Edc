using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record RevisionUpdated(
    Guid RevisionId,
    Guid DocumentId,
    Guid? ActorEmployeeId,
    string RevisionNumber,
    string FileReference,
    string? Metadata) : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => RevisionId;
}

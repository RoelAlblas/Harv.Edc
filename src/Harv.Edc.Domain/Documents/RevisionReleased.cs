using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record RevisionReleased(Guid RevisionId, Guid DocumentId) : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => RevisionId;
}

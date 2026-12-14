using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record RevisionCreated(Guid RevisionId, Guid DocumentId) : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => RevisionId;
}

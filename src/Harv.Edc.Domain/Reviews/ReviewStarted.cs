using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewStarted(Guid ReviewId, Guid RevisionId, Guid StartedById, IReadOnlyList<Guid> ReviewerIds)
    : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
}

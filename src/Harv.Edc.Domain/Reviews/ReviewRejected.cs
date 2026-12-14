using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewRejected(Guid ReviewId, Guid RevisionId, Guid RejectedById)
    : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
}

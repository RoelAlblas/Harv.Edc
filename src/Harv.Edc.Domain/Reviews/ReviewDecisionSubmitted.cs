using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewDecisionSubmitted(Guid ReviewId, Guid RevisionId, Guid EmployeeId, ReviewDecision Decision)
    : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
}

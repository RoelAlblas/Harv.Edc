using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewDecisionSubmitted(Guid ReviewId, Guid RevisionId, Guid EmployeeId, ReviewDecision Decision)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
    Guid? IAuditedActorEvent.ActorEmployeeId => EmployeeId;
}

using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewDecisionSubmitted(Guid ReviewId, SubjectType SubjectType, Guid SubjectId, Guid EmployeeId, ReviewDecision Decision)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
    Guid? IAuditedActorEvent.ActorEmployeeId => EmployeeId;
}

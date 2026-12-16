using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewRejected(Guid ReviewId, SubjectType SubjectType, Guid SubjectId, Guid RejectedById)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
    Guid? IAuditedActorEvent.ActorEmployeeId => RejectedById;
}

using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed record UserAccessFailed(Guid UserId, Guid? ActorEmployeeId, int FailedAccessCount) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => UserId;
}

using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed record UserLockedOut(Guid UserId, Guid? ActorEmployeeId, DateTimeOffset LockoutEndUtc) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => UserId;
}

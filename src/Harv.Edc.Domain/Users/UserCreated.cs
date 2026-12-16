using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed record UserCreated(Guid UserId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => UserId;
}

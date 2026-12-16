using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed record UserPasswordChanged(Guid UserId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => UserId;
}

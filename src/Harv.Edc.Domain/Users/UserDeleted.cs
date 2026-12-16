using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed record UserDeleted(Guid UserId, Guid? ActorEmployeeId, string Username, string Email) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => UserId;
}

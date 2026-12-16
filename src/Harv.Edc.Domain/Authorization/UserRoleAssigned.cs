using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed record UserRoleAssigned(Guid UserId, Guid RoleId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => UserId;
}

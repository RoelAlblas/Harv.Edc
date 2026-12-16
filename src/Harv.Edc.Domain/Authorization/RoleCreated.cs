using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed record RoleCreated(Guid RoleId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RoleId;
}

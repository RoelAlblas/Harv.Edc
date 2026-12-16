using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed record RoleDeleted(Guid RoleId, Guid? ActorEmployeeId, string Name) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RoleId;
}

using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed record RolePermissionGranted(Guid RoleId, Guid PermissionId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RoleId;
}

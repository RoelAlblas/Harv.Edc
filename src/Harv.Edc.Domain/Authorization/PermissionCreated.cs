using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed record PermissionCreated(Guid PermissionId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => PermissionId;
}

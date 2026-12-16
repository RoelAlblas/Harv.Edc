using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed record PermissionDeleted(Guid PermissionId, Guid? ActorEmployeeId, string Key) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => PermissionId;
}

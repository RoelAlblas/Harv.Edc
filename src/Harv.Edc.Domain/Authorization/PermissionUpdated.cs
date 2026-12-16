using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed record PermissionUpdated(
    Guid PermissionId, Guid? ActorEmployeeId,
    string Key, string Description,
    string PreviousKey, string PreviousDescription) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => PermissionId;
}

using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed record RoleUpdated(
    Guid RoleId, Guid? ActorEmployeeId,
    string Name, string Description, bool IsSystemRole,
    string PreviousName, string PreviousDescription, bool PreviousIsSystemRole) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RoleId;
}

using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed record UserUpdated(
    Guid UserId, Guid? ActorEmployeeId,
    string Username, string Email, string DisplayName, bool IsActive,
    string PreviousUsername, string PreviousEmail, string PreviousDisplayName, bool PreviousIsActive) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => UserId;
}

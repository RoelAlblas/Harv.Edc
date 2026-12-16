using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Users;

public sealed record UserTwoFactorChanged(Guid UserId, Guid? ActorEmployeeId, bool Enabled) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => UserId;
}

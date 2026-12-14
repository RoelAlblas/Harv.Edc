using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Projects;

public sealed record ProjectCreated(Guid ProjectId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ProjectId;
}

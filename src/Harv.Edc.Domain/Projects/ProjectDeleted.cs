using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Projects;

public sealed record ProjectDeleted(Guid ProjectId, Guid? ActorEmployeeId, string ProjectNumber) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ProjectId;
}

using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Distributions;

public sealed record DistributionCreated(
    Guid DistributionId,
    Guid RevisionId,
    Guid? ActorEmployeeId,
    IReadOnlyList<Guid> RecipientEmployeeIds) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RevisionId;
}

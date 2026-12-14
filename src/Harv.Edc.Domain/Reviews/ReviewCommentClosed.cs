using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewCommentClosed(Guid CommentId, Guid ReviewId, Guid RevisionId, ReviewCommentStatus Status, Guid ClosedById)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => CommentId;
    Guid? IAuditedActorEvent.ActorEmployeeId => ClosedById;
}

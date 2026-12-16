using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewCommentClosed(Guid CommentId, Guid ReviewId, SubjectType SubjectType, Guid SubjectId, ReviewCommentStatus Status, Guid ClosedById)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => CommentId;
    Guid? IAuditedActorEvent.ActorEmployeeId => ClosedById;
}

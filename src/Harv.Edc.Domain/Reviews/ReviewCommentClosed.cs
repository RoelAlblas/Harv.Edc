using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewCommentClosed(Guid CommentId, Guid ReviewId, Guid RevisionId, ReviewCommentStatus Status, Guid ClosedById)
    : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => CommentId;
}

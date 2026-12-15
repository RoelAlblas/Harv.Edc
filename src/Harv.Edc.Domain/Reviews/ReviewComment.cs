using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed class ReviewComment : Entity
{
    public Guid ReviewId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public string? Anchor { get; private set; }
    public Guid? ParentCommentId { get; private set; }
    public ReviewCommentStatus Status { get; private set; }
    public DateTimeOffset CreatedDate { get; private set; }
    public DateTimeOffset? ClosedDate { get; private set; }
    public Guid? ClosedById { get; private set; }

    private ReviewComment() { }

    internal ReviewComment(Guid reviewId, Guid authorEmployeeId, string text, string? anchor = null, Guid? parentCommentId = null)
    {
        if (authorEmployeeId == Guid.Empty)
            throw new DomainException("Comment author is required.");
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Comment text is required.");

        ReviewId = reviewId;
        AuthorId = authorEmployeeId;
        Text = text.Trim();
        Anchor = string.IsNullOrWhiteSpace(anchor) ? null : anchor.Trim();
        ParentCommentId = parentCommentId;
        Status = ReviewCommentStatus.Open;
        CreatedDate = DateTimeOffset.UtcNow;
    }

    internal void Close(ReviewCommentStatus status, Guid closedByEmployeeId)
    {
        if (Status != ReviewCommentStatus.Open)
            throw new DomainException("Only open review comments can be closed.");
        if (status == ReviewCommentStatus.Open)
            throw new DomainException("A review comment cannot be closed with status 'Open'.");
        if (closedByEmployeeId == Guid.Empty)
            throw new DomainException("The employee closing the comment is required.");

        Status = status;
        ClosedDate = DateTimeOffset.UtcNow;
        ClosedById = closedByEmployeeId;
    }
}

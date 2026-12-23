using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

/// <summary>
/// Cross-aggregate review rules that need the owning document in addition to the review itself.
/// </summary>
public static class ReviewPolicy
{
    public static void EnsureCanComment(Review review, Guid? documentOwnerId, Guid actorEmployeeId)
    {
        ArgumentNullException.ThrowIfNull(review);
        var isReviewer = review.Reviewers.Any(reviewer => reviewer.EmployeeId == actorEmployeeId);
        if (!isReviewer && documentOwnerId != actorEmployeeId)
            throw new DomainException("Only assigned reviewers and the document owner may comment on a review.");
    }

    public static void EnsureCanCloseComment(ReviewComment comment, Guid? documentOwnerId, Guid actorEmployeeId)
    {
        ArgumentNullException.ThrowIfNull(comment);
        if (comment.AuthorId != actorEmployeeId && documentOwnerId != actorEmployeeId)
            throw new DomainException("Only the comment author or the document owner may close a review comment.");
    }
}

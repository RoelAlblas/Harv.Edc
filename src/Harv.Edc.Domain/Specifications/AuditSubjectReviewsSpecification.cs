using System.Linq.Expressions;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Domain.Specifications;

public sealed class AuditSubjectReviewsSpecification(IReadOnlyCollection<Guid> subjectIds) : Specification<Review>
{
    public override Expression<Func<Review, bool>> ToExpression() =>
        review => subjectIds.Contains(review.Id)
            || review.Comments.Any(comment => subjectIds.Contains(comment.Id));
}

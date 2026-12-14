using System.Linq.Expressions;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Domain.Specifications;

public sealed class ReviewsByRevisionSpecification(Guid revisionId) : Specification<Review>
{
    public override Expression<Func<Review, bool>> ToExpression() =>
        review => review.RevisionId == revisionId;
}

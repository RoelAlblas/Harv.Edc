using System.Linq.Expressions;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Domain.Specifications;

public sealed class ReviewsBySubjectSpecification(SubjectType subjectType, Guid subjectId) : Specification<Review>
{
    public override Expression<Func<Review, bool>> ToExpression() =>
        review => review.SubjectType == subjectType && review.SubjectId == subjectId;
}

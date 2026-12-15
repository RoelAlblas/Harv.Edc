using System.Linq.Expressions;
using Harv.Edc.Domain.Distributions;

namespace Harv.Edc.Domain.Specifications;

public sealed class DistributionsByRevisionSpecification(Guid revisionId) : Specification<Distribution>
{
    public override Expression<Func<Distribution, bool>> ToExpression() =>
        distribution => distribution.RevisionId == revisionId;
}

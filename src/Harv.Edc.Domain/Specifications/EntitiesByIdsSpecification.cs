using System.Linq.Expressions;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Specifications;

public sealed class EntitiesByIdsSpecification<T>(IReadOnlyCollection<Guid> ids) : Specification<T>
    where T : Entity
{
    public override Expression<Func<T, bool>> ToExpression() =>
        entity => ids.Contains(entity.Id);
}

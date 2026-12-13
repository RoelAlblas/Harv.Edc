using System.Linq.Expressions;

namespace Harv.Edc.Domain.Specifications;

public interface ISpecification<T>
{
    Expression<Func<T, bool>> ToExpression();

    bool IsSatisfiedBy(T candidate);
}

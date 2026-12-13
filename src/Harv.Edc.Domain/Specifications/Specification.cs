using System.Linq.Expressions;

namespace Harv.Edc.Domain.Specifications;

public abstract class Specification<T> : ISpecification<T>
{
    public abstract Expression<Func<T, bool>> ToExpression();

    public bool IsSatisfiedBy(T candidate) =>
        ToExpression().Compile()(candidate);

    public Specification<T> And(Specification<T> other) => new AndSpec(this, other);

    public Specification<T> Or(Specification<T> other) => new OrSpec(this, other);

    public Specification<T> Not() => new NotSpec(this);

    private sealed class AndSpec(Specification<T> left, Specification<T> right) : Specification<T>
    {
        public override Expression<Func<T, bool>> ToExpression() => Combine(left, right, Expression.AndAlso);
    }

    private sealed class OrSpec(Specification<T> left, Specification<T> right) : Specification<T>
    {
        public override Expression<Func<T, bool>> ToExpression() => Combine(left, right, Expression.OrElse);
    }

    private sealed class NotSpec(Specification<T> inner) : Specification<T>
    {
        public override Expression<Func<T, bool>> ToExpression()
        {
            var param = Expression.Parameter(typeof(T));
            var expr = inner.ToExpression();
            var body = Expression.Not(new ParameterReplacer(expr.Parameters[0], param).Visit(expr.Body));
            return Expression.Lambda<Func<T, bool>>(body, param);
        }
    }

    private static Expression<Func<T, bool>> Combine(
        Specification<T> left,
        Specification<T> right,
        Func<Expression, Expression, Expression> combiner)
    {
        var param = Expression.Parameter(typeof(T));
        var leftExpr = left.ToExpression();
        var rightExpr = right.ToExpression();
        var leftBody = new ParameterReplacer(leftExpr.Parameters[0], param).Visit(leftExpr.Body);
        var rightBody = new ParameterReplacer(rightExpr.Parameters[0], param).Visit(rightExpr.Body);
        return Expression.Lambda<Func<T, bool>>(combiner(leftBody, rightBody), param);
    }

    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            node == from ? to : node;
    }
}

using System.Linq.Expressions;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Domain.Specifications;

public sealed class TwoFactorChallengesByUserSpecification(Guid userId) : Specification<TwoFactorChallenge>
{
    public override Expression<Func<TwoFactorChallenge, bool>> ToExpression() =>
        entity => entity.UserId == userId;
}

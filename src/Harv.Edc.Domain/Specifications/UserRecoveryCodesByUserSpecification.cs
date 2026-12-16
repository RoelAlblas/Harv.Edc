using System.Linq.Expressions;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Domain.Specifications;

public sealed class UserRecoveryCodesByUserSpecification(Guid userId) : Specification<UserRecoveryCode>
{
    public override Expression<Func<UserRecoveryCode, bool>> ToExpression() =>
        entity => entity.UserId == userId;
}

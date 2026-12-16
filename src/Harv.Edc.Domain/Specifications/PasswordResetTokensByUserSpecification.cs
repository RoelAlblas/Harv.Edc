using System.Linq.Expressions;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Domain.Specifications;

public sealed class PasswordResetTokensByUserSpecification(Guid userId) : Specification<PasswordResetToken>
{
    public override Expression<Func<PasswordResetToken, bool>> ToExpression() =>
        entity => entity.UserId == userId;
}

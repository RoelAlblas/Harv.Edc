using System.Linq.Expressions;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Domain.Specifications;

public sealed class LoginLinkTokensByUserSpecification(Guid userId) : Specification<LoginLinkToken>
{
    public override Expression<Func<LoginLinkToken, bool>> ToExpression() =>
        entity => entity.UserId == userId;
}

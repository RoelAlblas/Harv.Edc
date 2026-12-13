using System.Linq.Expressions;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Domain.Users;

public sealed class UserSearchSpecification(string term) : Specification<User>
{
    public override Expression<Func<User, bool>> ToExpression() =>
        user => user.DisplayName.Contains(term) || user.Email.Contains(term) || user.Username.Contains(term);
}

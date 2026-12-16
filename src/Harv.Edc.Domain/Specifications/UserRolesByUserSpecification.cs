using System.Linq.Expressions;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Domain.Specifications;

public sealed class UserRolesByUserSpecification(Guid userId) : Specification<UserRole>
{
    public override Expression<Func<UserRole, bool>> ToExpression() =>
        assignment => assignment.UserId == userId;
}

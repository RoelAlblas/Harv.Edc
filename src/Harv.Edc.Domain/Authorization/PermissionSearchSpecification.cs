using System.Linq.Expressions;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Domain.Authorization;

public sealed class PermissionSearchSpecification(string term) : Specification<Permission>
{
    public override Expression<Func<Permission, bool>> ToExpression() =>
        permission => permission.Key.Contains(term) || permission.Description.Contains(term);
}

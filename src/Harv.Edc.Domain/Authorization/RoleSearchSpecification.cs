using System.Linq.Expressions;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Domain.Authorization;

public sealed class RoleSearchSpecification(string term) : Specification<Role>
{
    public override Expression<Func<Role, bool>> ToExpression() =>
        role => role.Name.Contains(term) || role.Description.Contains(term);
}

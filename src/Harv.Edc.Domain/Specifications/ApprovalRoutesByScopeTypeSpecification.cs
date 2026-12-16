using System.Linq.Expressions;
using Harv.Edc.Domain.Approvals;

namespace Harv.Edc.Domain.Specifications;

public sealed class ApprovalRoutesByScopeTypeSpecification(ApprovalRouteScopeType scopeType) : Specification<ApprovalRoute>
{
    public override Expression<Func<ApprovalRoute, bool>> ToExpression() =>
        route => route.ScopeType == scopeType;
}

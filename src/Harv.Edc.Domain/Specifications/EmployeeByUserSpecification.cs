using System.Linq.Expressions;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Domain.Specifications;

public sealed class EmployeeByUserSpecification(Guid userId) : Specification<Employee>
{
    public override Expression<Func<Employee, bool>> ToExpression() =>
        employee => employee.UserId == userId;
}

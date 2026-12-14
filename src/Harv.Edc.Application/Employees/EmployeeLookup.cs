using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Employees;

internal static class EmployeeLookup
{
    public static async Task<Employee?> FindByUserAsync(
        IRepository<Employee> employees,
        Guid userId,
        CancellationToken cancellationToken) =>
        (await employees.FindAsync(new EmployeeByUserSpecification(userId), cancellationToken)).FirstOrDefault();
}

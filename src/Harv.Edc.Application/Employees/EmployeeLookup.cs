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

    public static async Task<Dictionary<Guid, Employee>> FindByIdsAsync(
        IRepository<Employee> employees,
        IEnumerable<Guid> employeeIds,
        CancellationToken cancellationToken) =>
        (await employees.FindAsync(new EntitiesByIdsSpecification<Employee>(employeeIds.Distinct().ToArray()), cancellationToken))
            .ToDictionary(employee => employee.Id);
}

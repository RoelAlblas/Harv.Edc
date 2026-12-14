using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Employees;

public sealed class LookupEmployeesHandler(IRepository<Employee> repositoryEmployees)
    : IRequestHandler<LookupEmployeesInput, Result<EmployeeLookupResult>>
{
    public async Task<Result<EmployeeLookupResult>> HandleAsync(
        LookupEmployeesInput input,
        CancellationToken cancellationToken = default)
    {
        var employees = await repositoryEmployees.GetAllAsync(cancellationToken);
        var items = employees
            .OrderBy(employee => employee.Name)
            .Select(employee => new EmployeeLookupResult.Item(employee.Id, employee.EmployeeNumber, employee.Name))
            .ToArray();
        return Result<EmployeeLookupResult>.Ok(new EmployeeLookupResult(items));
    }
}

using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Employees;

public sealed class ListEmployeesHandler(
    IRepository<Employee> repositoryEmployees,
    IRepository<User> repositoryUsers)
    : IRequestHandler<ListEmployeesInput, Result<ListEmployeesResult>>
{
    public Task<Result<ListEmployeesResult>> HandleAsync(
        ListEmployeesInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListEmployeesResult>(async () =>
        {
            var employees = input.UserId is { } userId
                ? await repositoryEmployees.FindAsync(new EmployeeByUserSpecification(userId), cancellationToken)
                : await repositoryEmployees.GetAllAsync(cancellationToken);

            var userNames = employees.Any(employee => employee.UserId is not null)
                ? (await repositoryUsers.GetAllAsync(cancellationToken)).ToDictionary(user => user.Id, user => user.DisplayName)
                : [];
            return Result<ListEmployeesResult>.Ok(new ListEmployeesResult(employees.Select(employee =>
                new ListEmployeesResult.Item(employee.Id, employee.EmployeeNumber, employee.Name, employee.UserId,
                    employee.UserId is { } id && userNames.TryGetValue(id, out var name) ? name : null)).ToArray()));
        });
}

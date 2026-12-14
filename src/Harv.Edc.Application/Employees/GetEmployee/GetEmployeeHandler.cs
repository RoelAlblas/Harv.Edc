using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Employees;

public sealed class GetEmployeeHandler(
    IRepository<Employee> repositoryEmployees,
    IRepository<User> repositoryUsers)
    : IRequestHandler<GetEmployeeInput, Result<GetEmployeeResult>>
{
    public Task<Result<GetEmployeeResult>> HandleAsync(
        GetEmployeeInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<GetEmployeeResult>(async () =>
        {
            var employee = await repositoryEmployees.GetByIdAsync(input.Id, cancellationToken);
            if (employee is null)
                return new Error.NotFound();

            var user = employee.UserId is { } userId
                ? await repositoryUsers.GetByIdAsync(userId, cancellationToken)
                : null;
            return Result<GetEmployeeResult>.Ok(new GetEmployeeResult(employee.Id, employee.EmployeeNumber, employee.Name, employee.UserId, user?.DisplayName));
        });
}

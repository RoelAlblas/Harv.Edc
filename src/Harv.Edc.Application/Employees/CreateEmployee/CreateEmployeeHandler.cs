using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Administration;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Employees;

public sealed class CreateEmployeeHandler(
    IRepository<Employee> repositoryEmployees,
    IRepository<User> repositoryUsers,
    IUnitOfWork unitOfWork,
    IValidator<CreateEmployeeInput> validator)
    : IRequestHandler<CreateEmployeeInput, Result<CreateEmployeeResult>>
{
    public Task<Result<CreateEmployeeResult>> HandleAsync(
        CreateEmployeeInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<CreateEmployeeResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            User? user = null;
            if (input.UserId is { } userId)
            {
                user = await repositoryUsers.GetByIdAsync(userId, cancellationToken);
                if (user is null)
                    return Result<CreateEmployeeResult>.NotFound();
            }

            var employee = new Employee(input.EmployeeNumber, input.Name, user);
            await AdministrationChecks.EmployeeIsUniqueAsync(repositoryEmployees, employee.EmployeeNumber, null, cancellationToken);
            await repositoryEmployees.AddAsync(employee, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<CreateEmployeeResult>.Ok(new CreateEmployeeResult(employee.Id, employee.EmployeeNumber, employee.Name, employee.UserId));
        });
}

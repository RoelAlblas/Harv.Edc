using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Administration;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Employees;

public sealed class UpdateEmployeeHandler(
    IRepository<Employee> repositoryEmployees,
    IRepository<User> repositoryUsers,
    IUnitOfWork unitOfWork,
    IValidator<UpdateEmployeeInput> validator)
    : IRequestHandler<UpdateEmployeeInput, Result<UpdateEmployeeResult>>
{
    public Task<Result<UpdateEmployeeResult>> HandleAsync(
        UpdateEmployeeInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<UpdateEmployeeResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var employee = await repositoryEmployees.GetByIdAsync(input.Id, cancellationToken);
            if (employee is null)
                return new Error.NotFound();

            User? user = null;
            if (input.UserId is { } userId)
            {
                user = await repositoryUsers.GetByIdAsync(userId, cancellationToken);
                if (user is null)
                    return Result<UpdateEmployeeResult>.NotFound();
            }

            await AdministrationChecks.EmployeeIsUniqueAsync(repositoryEmployees, input.EmployeeNumber.Trim(), input.Id, cancellationToken);
            employee.Update(input.EmployeeNumber, input.Name, user);
            await repositoryEmployees.UpdateAsync(employee, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<UpdateEmployeeResult>.Ok(new UpdateEmployeeResult(employee.Id, employee.EmployeeNumber, employee.Name, employee.UserId));
        });
}

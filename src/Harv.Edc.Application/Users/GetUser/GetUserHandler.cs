using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Users;

public sealed class GetUserHandler(IRepository<User> users, IRepository<Employee> employees)
    : IRequestHandler<GetUserInput, Result<GetUserResult>>
{
    public Task<Result<GetUserResult>> HandleAsync(GetUserInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<GetUserResult>(async () =>
        {
            var user = await users.GetByIdAsync(input.Id, cancellationToken);
            if (user is null)
                return new Error.NotFound();
            var employee = await EmployeeLookup.FindByUserAsync(employees, user.Id, cancellationToken);
            return Result<GetUserResult>.Ok(new GetUserResult(user.Id, user.Username, user.Email, user.DisplayName, user.IsActive, user.CreatedAtUtc, employee?.Id, user.PasswordHash is not null, user.TwoFactorEnabled));
        });
}

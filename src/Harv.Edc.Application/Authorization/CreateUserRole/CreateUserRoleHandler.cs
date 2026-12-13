using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Administration;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Authorization;

public sealed class CreateUserRoleHandler(IRepository<UserRole> assignments, IRepository<User> users, IRepository<Role> roles, IUnitOfWork unitOfWork, FluentValidation.IValidator<CreateUserRoleInput> validator)
    : IRequestHandler<CreateUserRoleInput, Result<CreateUserRoleResult>>
{
    public Task<Result<CreateUserRoleResult>> HandleAsync(CreateUserRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<CreateUserRoleResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            await AdministrationChecks.UserRoleIsValidAsync(assignments, users, roles, input.UserId, input.RoleId, null, cancellationToken);
            var assignment = new UserRole(input.UserId, input.RoleId);
            await assignments.AddAsync(assignment, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<CreateUserRoleResult>.Ok(new CreateUserRoleResult(assignment.Id, assignment.UserId, assignment.RoleId, assignment.AssignedAtUtc));
        });
}

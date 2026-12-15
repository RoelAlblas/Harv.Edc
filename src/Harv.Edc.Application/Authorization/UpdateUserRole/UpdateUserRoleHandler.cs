using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Administration;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Authorization;

public sealed class UpdateUserRoleHandler(IRepository<UserRole> assignments, IRepository<User> users, IRepository<Role> roles, IUnitOfWork unitOfWork, FluentValidation.IValidator<UpdateUserRoleInput> validator) : IRequestHandler<UpdateUserRoleInput, Result<UpdateUserRoleResult>>
{
    public Task<Result<UpdateUserRoleResult>> HandleAsync(UpdateUserRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<UpdateUserRoleResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var assignment = await assignments.GetByIdAsync(input.Id, cancellationToken);
            if (assignment is null)
                return new Error.NotFound();
            await AdministrationChecks.UserRoleIsValidAsync(assignments, users, roles, input.UserId, input.RoleId, input.Id, cancellationToken);
            if (assignment.RoleId != input.RoleId)
                await AdministrationChecks.LastAdministratorRemainsAsync(assignments, roles, assignment.RoleId, input.Id, cancellationToken);
            assignment.Update(input.UserId, input.RoleId);
            await assignments.UpdateAsync(assignment, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<UpdateUserRoleResult>.Ok(new UpdateUserRoleResult(assignment.Id, assignment.UserId, assignment.RoleId, assignment.AssignedAtUtc));
        });
}

using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Administration;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class DeleteUserRoleHandler(IRepository<UserRole> assignments, IRepository<Role> roles, IUnitOfWork unitOfWork) : IRequestHandler<DeleteUserRoleInput, Result<DeleteUserRoleResult>>
{
    public Task<Result<DeleteUserRoleResult>> HandleAsync(DeleteUserRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteUserRoleResult>(async () =>
        {
            var assignment = await assignments.GetByIdAsync(input.Id, cancellationToken);
            if (assignment is null)
                return new Error.NotFound();
            await AdministrationChecks.LastAdministratorRemainsAsync(assignments, roles, assignment.RoleId, input.Id, cancellationToken);
            assignment.Unassign();
            if (!await assignments.DeleteAsync(input.Id, cancellationToken))
                return new Error.NotFound();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteUserRoleResult>.Ok(new DeleteUserRoleResult(input.Id));
        });
}

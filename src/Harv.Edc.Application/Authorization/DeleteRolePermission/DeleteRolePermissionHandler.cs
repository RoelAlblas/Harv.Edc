using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class DeleteRolePermissionHandler(IRepository<RolePermission> assignments, IUnitOfWork unitOfWork) : IRequestHandler<DeleteRolePermissionInput, Result<DeleteRolePermissionResult>>
{
    public Task<Result<DeleteRolePermissionResult>> HandleAsync(DeleteRolePermissionInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteRolePermissionResult>(async () =>
        {
            var assignment = await assignments.GetByIdAsync(input.Id, cancellationToken);
            if (assignment is null)
                return new Error.NotFound();
            assignment.Revoke();
            if (!await assignments.DeleteAsync(input.Id, cancellationToken))
                return new Error.NotFound();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteRolePermissionResult>.Ok(new DeleteRolePermissionResult(input.Id));
        });
}

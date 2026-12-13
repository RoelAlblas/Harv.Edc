using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Administration;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class DeletePermissionHandler(IRepository<Permission> permissions, IRepository<RolePermission> assignments, IUnitOfWork unitOfWork) : IRequestHandler<DeletePermissionInput, Result<DeletePermissionResult>>
{
    public Task<Result<DeletePermissionResult>> HandleAsync(DeletePermissionInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeletePermissionResult>(async () =>
        {
            if (await permissions.GetByIdAsync(input.Id, cancellationToken) is null)
                return new Error.NotFound();
            await AdministrationChecks.PermissionIsUnassignedAsync(assignments, input.Id, cancellationToken);
            if (!await permissions.DeleteAsync(input.Id, cancellationToken))
                return new Error.NotFound();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeletePermissionResult>.Ok(new DeletePermissionResult(input.Id));
        });
}

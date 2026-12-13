using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Administration;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class UpdatePermissionHandler(IRepository<Permission> permissions, IUnitOfWork unitOfWork, FluentValidation.IValidator<UpdatePermissionInput> validator) : IRequestHandler<UpdatePermissionInput, Result<UpdatePermissionResult>>
{
    public Task<Result<UpdatePermissionResult>> HandleAsync(UpdatePermissionInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<UpdatePermissionResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var permission = await permissions.GetByIdAsync(input.Id, cancellationToken);
            if (permission is null)
                return new Error.NotFound();
            await AdministrationChecks.PermissionIsUniqueAsync(permissions, input.Key.Trim(), input.Id, cancellationToken);
            permission.Update(input.Key, input.Description);
            await permissions.UpdateAsync(permission, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<UpdatePermissionResult>.Ok(new UpdatePermissionResult(permission.Id, permission.Key, permission.Description, permission.CreatedAtUtc));
        });
}

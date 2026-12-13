using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Administration;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class CreatePermissionHandler(IRepository<Permission> permissions, IUnitOfWork unitOfWork, FluentValidation.IValidator<CreatePermissionInput> validator)
    : IRequestHandler<CreatePermissionInput, Result<CreatePermissionResult>>
{
    public Task<Result<CreatePermissionResult>> HandleAsync(CreatePermissionInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<CreatePermissionResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var permission = new Permission(input.Key, input.Description);
            await AdministrationChecks.PermissionIsUniqueAsync(permissions, permission.Key, null, cancellationToken);
            await permissions.AddAsync(permission, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<CreatePermissionResult>.Ok(new CreatePermissionResult(permission.Id, permission.Key, permission.Description, permission.CreatedAtUtc));
        });
}

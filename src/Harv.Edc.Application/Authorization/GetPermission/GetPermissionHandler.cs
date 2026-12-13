using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class GetPermissionHandler(IRepository<Permission> permissions)
    : IRequestHandler<GetPermissionInput, Result<GetPermissionResult>>
{
    public Task<Result<GetPermissionResult>> HandleAsync(GetPermissionInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<GetPermissionResult>(async () =>
        {
            var permission = await permissions.GetByIdAsync(input.Id, cancellationToken);
            if (permission is null)
                return new Error.NotFound();
            return Result<GetPermissionResult>.Ok(new GetPermissionResult(permission.Id, permission.Key, permission.Description, permission.CreatedAtUtc));
        });
}

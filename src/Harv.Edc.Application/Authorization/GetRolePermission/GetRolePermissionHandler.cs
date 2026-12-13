using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class GetRolePermissionHandler(IRepository<RolePermission> assignments) : IRequestHandler<GetRolePermissionInput, Result<GetRolePermissionResult>>
{
    public Task<Result<GetRolePermissionResult>> HandleAsync(GetRolePermissionInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<GetRolePermissionResult>(async () =>
        {
            var assignment = await assignments.GetByIdAsync(input.Id, cancellationToken);
            if (assignment is null)
                return new Error.NotFound();
            return Result<GetRolePermissionResult>.Ok(new GetRolePermissionResult(assignment.Id, assignment.RoleId, assignment.PermissionId, assignment.GrantedAtUtc));
        });
}

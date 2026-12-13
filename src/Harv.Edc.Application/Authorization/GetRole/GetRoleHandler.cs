using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class GetRoleHandler(IRepository<Role> roles)
    : IRequestHandler<GetRoleInput, Result<GetRoleResult>>
{
    public Task<Result<GetRoleResult>> HandleAsync(GetRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<GetRoleResult>(async () =>
        {
            var role = await roles.GetByIdAsync(input.Id, cancellationToken);
            if (role is null)
                return new Error.NotFound();
            return Result<GetRoleResult>.Ok(new GetRoleResult(role.Id, role.Name, role.Description, role.IsSystemRole, role.CreatedAtUtc));
        });
}

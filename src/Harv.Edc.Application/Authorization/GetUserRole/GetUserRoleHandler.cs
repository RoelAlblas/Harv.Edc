using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class GetUserRoleHandler(IRepository<UserRole> assignments) : IRequestHandler<GetUserRoleInput, Result<GetUserRoleResult>>
{
    public Task<Result<GetUserRoleResult>> HandleAsync(GetUserRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<GetUserRoleResult>(async () =>
        {
            var assignment = await assignments.GetByIdAsync(input.Id, cancellationToken);
            if (assignment is null)
                return new Error.NotFound();
            return Result<GetUserRoleResult>.Ok(new GetUserRoleResult(assignment.Id, assignment.UserId, assignment.RoleId, assignment.AssignedAtUtc));
        });
}

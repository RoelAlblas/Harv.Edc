using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class UpdateRolePermissionHandler(IRepository<RolePermission> assignments, IUnitOfWork unitOfWork, FluentValidation.IValidator<UpdateRolePermissionInput> validator) : IRequestHandler<UpdateRolePermissionInput, Result<UpdateRolePermissionResult>>
{
    public Task<Result<UpdateRolePermissionResult>> HandleAsync(UpdateRolePermissionInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<UpdateRolePermissionResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var assignment = await assignments.GetByIdAsync(input.Id, cancellationToken);
            if (assignment is null)
                return new Error.NotFound();
            assignment.Update(input.RoleId, input.PermissionId);
            await assignments.UpdateAsync(assignment, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<UpdateRolePermissionResult>.Ok(new UpdateRolePermissionResult(assignment.Id, assignment.RoleId, assignment.PermissionId, assignment.GrantedAtUtc));
        });
}

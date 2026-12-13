using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class CreateRolePermissionHandler(IRepository<RolePermission> assignments, IUnitOfWork unitOfWork, FluentValidation.IValidator<CreateRolePermissionInput> validator) : IRequestHandler<CreateRolePermissionInput, Result<CreateRolePermissionResult>>
{
    public Task<Result<CreateRolePermissionResult>> HandleAsync(CreateRolePermissionInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<CreateRolePermissionResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var assignment = new RolePermission(input.RoleId, input.PermissionId);
            await assignments.AddAsync(assignment, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<CreateRolePermissionResult>.Ok(new CreateRolePermissionResult(assignment.Id, assignment.RoleId, assignment.PermissionId, assignment.GrantedAtUtc));
        });
}

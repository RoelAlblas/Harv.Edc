using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class UpdateRoleHandler(IRepository<Role> roles, IUnitOfWork unitOfWork, FluentValidation.IValidator<UpdateRoleInput> validator) : IRequestHandler<UpdateRoleInput, Result<UpdateRoleResult>>
{
    public Task<Result<UpdateRoleResult>> HandleAsync(UpdateRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<UpdateRoleResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var role = await roles.GetByIdAsync(input.Id, cancellationToken);
            if (role is null)
                return new Error.NotFound();
            role.Update(input.Name, input.Description, input.IsSystemRole);
            await roles.UpdateAsync(role, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<UpdateRoleResult>.Ok(new UpdateRoleResult(role.Id, role.Name, role.Description, role.IsSystemRole, role.CreatedAtUtc));
        });
}

using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class CreateRoleHandler(IRepository<Role> roles, IUnitOfWork unitOfWork, FluentValidation.IValidator<CreateRoleInput> validator) : IRequestHandler<CreateRoleInput, Result<CreateRoleResult>>
{
    public Task<Result<CreateRoleResult>> HandleAsync(CreateRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<CreateRoleResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var role = new Role(input.Name, input.Description, input.IsSystemRole);
            await roles.AddAsync(role, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<CreateRoleResult>.Ok(new CreateRoleResult(role.Id, role.Name, role.Description, role.IsSystemRole, role.CreatedAtUtc));
        });
}

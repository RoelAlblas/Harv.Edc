using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class DeleteRoleHandler(IRepository<Role> roles, IUnitOfWork unitOfWork) : IRequestHandler<DeleteRoleInput, Result<DeleteRoleResult>>
{
    public Task<Result<DeleteRoleResult>> HandleAsync(DeleteRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteRoleResult>(async () =>
        {
            if (!await roles.DeleteAsync(input.Id, cancellationToken))
                return new Error.NotFound();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteRoleResult>.Ok(new DeleteRoleResult(input.Id));
        });
}

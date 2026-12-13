using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class DeleteUserRoleHandler(IRepository<UserRole> assignments, IUnitOfWork unitOfWork) : IRequestHandler<DeleteUserRoleInput, Result<DeleteUserRoleResult>>
{
    public Task<Result<DeleteUserRoleResult>> HandleAsync(DeleteUserRoleInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteUserRoleResult>(async () =>
        {
            if (!await assignments.DeleteAsync(input.Id, cancellationToken))
                return new Error.NotFound();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteUserRoleResult>.Ok(new DeleteUserRoleResult(input.Id));
        });
}

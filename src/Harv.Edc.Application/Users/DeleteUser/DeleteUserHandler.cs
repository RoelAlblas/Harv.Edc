using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Users;

public sealed class DeleteUserHandler(IRepository<User> users, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteUserInput, Result<DeleteUserResult>>
{
    public Task<Result<DeleteUserResult>> HandleAsync(DeleteUserInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteUserResult>(async () =>
        {
            if (!await users.DeleteAsync(input.Id, cancellationToken))
                return new Error.NotFound();

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteUserResult>.Ok(new DeleteUserResult(input.Id));
        });
}

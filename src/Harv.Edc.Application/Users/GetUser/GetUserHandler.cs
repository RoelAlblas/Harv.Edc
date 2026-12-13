using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Users;

public sealed class GetUserHandler(IRepository<User> users) : IRequestHandler<GetUserInput, Result<GetUserResult>>
{
    public Task<Result<GetUserResult>> HandleAsync(GetUserInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<GetUserResult>(async () =>
        {
            var user = await users.GetByIdAsync(input.Id, cancellationToken);
            if (user is null)
                return new Error.NotFound();
            return Result<GetUserResult>.Ok(new GetUserResult(user.Id, user.Username, user.Email, user.DisplayName, user.IsActive, user.CreatedAtUtc));
        });
}

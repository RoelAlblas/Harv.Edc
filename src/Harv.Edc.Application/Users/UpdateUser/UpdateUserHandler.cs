using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Administration;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Users;

public sealed class UpdateUserHandler(IRepository<User> users, IUnitOfWork unitOfWork, FluentValidation.IValidator<UpdateUserInput> validator) : IRequestHandler<UpdateUserInput, Result<UpdateUserResult>>
{
    public Task<Result<UpdateUserResult>> HandleAsync(UpdateUserInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<UpdateUserResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var user = await users.GetByIdAsync(input.Id, cancellationToken);
            if (user is null)
                return new Error.NotFound();
            await AdministrationChecks.UserIsUniqueAsync(users, input.Username.Trim(), input.Email.Trim(), input.Id, cancellationToken);
            user.Update(input.Username, input.Email, input.DisplayName, input.IsActive);
            await users.UpdateAsync(user, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<UpdateUserResult>.Ok(new UpdateUserResult(user.Id, user.Username, user.Email, user.DisplayName, user.IsActive, user.CreatedAtUtc));
        });
}

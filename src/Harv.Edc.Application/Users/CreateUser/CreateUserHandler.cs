using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Administration;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Users;

public sealed class CreateUserHandler(IRepository<User> users, IUnitOfWork unitOfWork, IPasswordAuthService passwordAuth, FluentValidation.IValidator<CreateUserInput> validator)
    : IRequestHandler<CreateUserInput, Result<CreateUserResult>>
{
    public Task<Result<CreateUserResult>> HandleAsync(CreateUserInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<CreateUserResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var user = new User(input.Username, input.Email, input.DisplayName);
            await AdministrationChecks.UserIsUniqueAsync(users, user.Username, user.Email, null, cancellationToken);
            await users.AddAsync(user, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            var activation = await passwordAuth.SendAccountActivationAsync(user.Id, cancellationToken);
            return Result<CreateUserResult>.Ok(new CreateUserResult(user.Id, user.Username, user.Email, user.DisplayName, user.IsActive, user.CreatedAtUtc, activation == AccountActivationStatus.Sent));
        });
}

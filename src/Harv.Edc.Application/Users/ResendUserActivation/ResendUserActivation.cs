using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Users;

public sealed record ResendUserActivationInput(Guid UserId) : IRequest<Result<ResendUserActivationResult>>;

public sealed class ResendUserActivationHandler(IPasswordAuthService passwordAuth)
    : IRequestHandler<ResendUserActivationInput, Result<ResendUserActivationResult>>
{
    public Task<Result<ResendUserActivationResult>> HandleAsync(ResendUserActivationInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ResendUserActivationResult>(async () =>
            await passwordAuth.SendAccountActivationAsync(input.UserId, cancellationToken) switch
            {
                AccountActivationStatus.Sent => Result<ResendUserActivationResult>.Ok(new ResendUserActivationResult(input.UserId)),
                AccountActivationStatus.UserNotFound => new Error.NotFound(),
                AccountActivationStatus.AlreadyActivated => new Error.Conflict("The user has already activated their account."),
                _ => new Error.Conflict("Password sign-in is not enabled."),
            });
}

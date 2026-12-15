using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Auth;

public sealed record RequestPasswordResetInput(string Email) : IRequest<Result<RequestPasswordResetResult>>;

public sealed class RequestPasswordResetInputValidator : AbstractValidator<RequestPasswordResetInput>
{
    public RequestPasswordResetInputValidator()
    {
        RuleFor(input => input.Email).NotEmpty().EmailAddress().WithMessage("A valid email address is required.");
    }
}

public sealed class RequestPasswordResetHandler(IPasswordAuthService passwordAuth, IValidator<RequestPasswordResetInput> validator)
    : IRequestHandler<RequestPasswordResetInput, Result<RequestPasswordResetResult>>
{
    public async Task<Result<RequestPasswordResetResult>> HandleAsync(RequestPasswordResetInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        await passwordAuth.RequestPasswordResetAsync(input.Email, cancellationToken);
        return Result<RequestPasswordResetResult>.Ok(new RequestPasswordResetResult());
    }
}

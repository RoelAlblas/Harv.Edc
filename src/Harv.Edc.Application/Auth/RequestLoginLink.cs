using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Auth;

public sealed class RequestLoginLink(ILoginLinkService loginLinks, IValidator<RequestLoginLinkInput> validator)
    : IRequestHandler<RequestLoginLinkInput, Result<RequestLoginLinkResult>>
{
    public async Task<Result<RequestLoginLinkResult>> HandleAsync(RequestLoginLinkInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        await loginLinks.RequestAsync(input.Email, cancellationToken);
        return Result<RequestLoginLinkResult>.Ok(new RequestLoginLinkResult());
    }
}

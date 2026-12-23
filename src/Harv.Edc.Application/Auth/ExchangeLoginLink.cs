using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Auth;

public sealed class ExchangeLoginLink(ILoginLinkService loginLinks, IValidator<TokenRequest> validator)
    : IRequestHandler<TokenRequest, Result<ExchangeLoginLinkResult>>
{
    public async Task<Result<ExchangeLoginLinkResult>> HandleAsync(TokenRequest input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        var token = await loginLinks.ExchangeAsync(input.Token, cancellationToken);
        if (token is null)
            return new Error.InvalidCredentials();
        return Result<ExchangeLoginLinkResult>.Ok(new ExchangeLoginLinkResult(token.Token, token.ExpiresInSeconds, token.UserId));
    }
}

using System.Diagnostics;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Auth;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Auth.IssueToken;

public static class IssueTokenEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("/token", Handle)
            .WithSummary("Exchange a one-time email login link for a JWT bearer token")
            .WithDescription("Exchange the one-time token received in an email link for a JWT. Send it as \"Authorization: Bearer <token>\" on authenticated API endpoints.");

    private static async Task<Results<Ok<ExchangeLoginLinkResult>, UnauthorizedHttpResult, ProblemHttpResult>> Handle(
        [FromBody] IssueTokenRequest request,
        IRequestHandler<TokenRequest, Result<ExchangeLoginLinkResult>> handler,
        IRefreshTokenService refreshTokens,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new TokenRequest(request.Token!), cancellationToken);
        if (result is Result<ExchangeLoginLinkResult>.Success success)
        {
            RefreshSessionCookies.Set(context.Response, await refreshTokens.IssueAsync(success.Value.UserId, cancellationToken));
            return TypedResults.Ok(success.Value);
        }
        return result switch
        {
            Result<ExchangeLoginLinkResult>.Failure { Error: Error.InvalidCredentials } => TypedResults.Unauthorized(),
            Result<ExchangeLoginLinkResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new UnreachableException(),
        };
    }
}

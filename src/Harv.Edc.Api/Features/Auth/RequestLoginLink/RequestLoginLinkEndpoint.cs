using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Auth;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Harv.Edc.Api.Features.Auth.RequestLoginLink;

public static class RequestLoginLinkEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("/login-link", Handle)
            .WithSummary("Request a passwordless login link");

    private static async Task<Results<Ok, ProblemHttpResult>> Handle(
        [FromBody] RequestLoginLinkRequest request,
        IRequestHandler<RequestLoginLinkInput, Result<RequestLoginLinkResult>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new RequestLoginLinkInput(request.Email!), cancellationToken);
        return result switch
        {
            Result<RequestLoginLinkResult>.Success => TypedResults.Ok(),
            Result<RequestLoginLinkResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }
}

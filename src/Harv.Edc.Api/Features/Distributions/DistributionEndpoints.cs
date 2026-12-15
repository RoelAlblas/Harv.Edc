using System.Security.Claims;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Distributions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Distributions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Distributions;

public static class DistributionEndpoints
{
    public static void MapRevisionRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}/distributions", List).RequireAuthorization("distributions.view");
        group.MapPost("/{id:guid}/distributions", Create).RequireAuthorization("distributions.create");
    }

    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/{id:guid}/confirm", Confirm).RequireAuthorization();
    }

    private static async Task<Results<Ok<ListDistributionsResult>, ProblemHttpResult>> List(
        Guid id,
        IRequestHandler<ListDistributionsInput, Result<ListDistributionsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListDistributionsInput(id), cancellationToken)).ToOk();

    private static async Task<IResult> Create(
        Guid id,
        [FromBody] CreateDistributionRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<CreateDistributionInput, Result<DistributionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(request.ToInput(id, userId), cancellationToken))
            .ToCreatedAt(result => $"/api/distributions/{result.Id}");
    }

    private static async Task<IResult> Confirm(
        Guid id,
        ClaimsPrincipal principal,
        IRequestHandler<ConfirmReceiptInput, Result<DistributionResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new ConfirmReceiptInput(id, userId), cancellationToken)).ToOk();
    }
}

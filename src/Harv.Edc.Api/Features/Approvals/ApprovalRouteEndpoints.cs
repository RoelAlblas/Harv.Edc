using System.Security.Claims;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Approvals;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Approvals;

public static class ApprovalRouteEndpoints
{
    public static void Map(RouteGroupBuilder projects, RouteGroupBuilder routes)
    {
        var projectRoutes = projects.MapGroup("/{projectId:guid}/approval-routes")
            .WithTags("Approval routes");
        projectRoutes.MapGet("/", List).RequireAuthorization("projects.view");
        projectRoutes.MapPost("/", Create).RequireAuthorization("projects.update");
        projectRoutes.MapGet("/{routeId:guid}", Get).RequireAuthorization("projects.view");
        projectRoutes.MapPatch("/{routeId:guid}", Update).RequireAuthorization("projects.update");
        projectRoutes.MapDelete("/{routeId:guid}", Delete).RequireAuthorization("projects.update");

        routes.MapGet("/", ListAll).RequireAuthorization("projects.view");
        routes.MapGet("/{routeId:guid}", GetById).RequireAuthorization("projects.view");
    }

    private static async Task<IResult> List(
        Guid projectId,
        IRequestHandler<ListApprovalRoutesInput, Result<ListApprovalRoutesResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListApprovalRoutesInput(projectId), cancellationToken)).ToOk();

    private static async Task<IResult> ListAll(
        [FromQuery] Guid? projectId,
        IRequestHandler<ListApprovalRoutesInput, Result<ListApprovalRoutesResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListApprovalRoutesInput(projectId), cancellationToken)).ToOk();

    private static async Task<IResult> Create(
        Guid projectId,
        [FromBody] CreateApprovalRouteRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<CreateApprovalRouteInput, Result<ApprovalRouteResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(request.ToInput(projectId, userId), cancellationToken)).ToCreated();
    }

    private static async Task<IResult> Get(
        Guid projectId,
        Guid routeId,
        IRequestHandler<GetApprovalRouteInput, Result<ApprovalRouteResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetApprovalRouteInput(routeId, projectId), cancellationToken)).ToOk();

    private static async Task<IResult> GetById(
        Guid routeId,
        IRequestHandler<GetApprovalRouteInput, Result<ApprovalRouteResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetApprovalRouteInput(routeId), cancellationToken)).ToOk();

    private static async Task<IResult> Update(
        Guid projectId,
        Guid routeId,
        [FromBody] UpdateApprovalRouteRequest request,
        ClaimsPrincipal principal,
        IRequestHandler<UpdateApprovalRouteInput, Result<ApprovalRouteResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(request.ToInput(routeId, projectId, userId), cancellationToken)).ToOk();
    }

    private static async Task<IResult> Delete(
        Guid projectId,
        Guid routeId,
        ClaimsPrincipal principal,
        IRequestHandler<DeleteApprovalRouteInput, Result<DeleteApprovalRouteResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();

        return (await handler.HandleAsync(new DeleteApprovalRouteInput(routeId, projectId, userId), cancellationToken)).ToNoContent();
    }
}

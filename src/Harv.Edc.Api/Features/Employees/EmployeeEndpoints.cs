using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Employees;

public static class EmployeeEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Create);
        group.MapGet("/", List);
        group.MapGet("/{id:guid}", Get);
        group.MapPut("/{id:guid}", Update);
        group.MapDelete("/{id:guid}", Delete);
    }

    public static void MapLookup(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/employees/lookup", Lookup)
            .WithTags("Employees")
            .RequireAuthorization(policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => context.User.Claims.Any(claim => claim.Type == "permission" &&
                    (string.Equals(claim.Value, "reviews.manage", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(claim.Value, "distributions.create", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(claim.Value, "documents.create", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(claim.Value, "documents.update", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(claim.Value, "projects.update", StringComparison.OrdinalIgnoreCase)))));

    private static async Task<Results<Ok<EmployeeLookupResult>, ProblemHttpResult>> Lookup(
        IRequestHandler<LookupEmployeesInput, Result<EmployeeLookupResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new LookupEmployeesInput(), cancellationToken)).ToOk();

    private static async Task<Results<Created<CreateEmployeeResult>, ProblemHttpResult>> Create(
        [FromBody] CreateEmployeeRequest request,
        IRequestHandler<CreateEmployeeInput, Result<CreateEmployeeResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToInput(), cancellationToken)).ToCreatedAt(result => $"/api/employees/{result.Id}");

    private static async Task<Results<Ok<ListEmployeesResult>, ProblemHttpResult>> List(
        [FromQuery] Guid? userId,
        IRequestHandler<ListEmployeesInput, Result<ListEmployeesResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListEmployeesInput(userId), cancellationToken)).ToOk();

    private static async Task<Results<Ok<GetEmployeeResult>, ProblemHttpResult>> Get(
        Guid id,
        IRequestHandler<GetEmployeeInput, Result<GetEmployeeResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetEmployeeInput(id), cancellationToken)).ToOk();

    private static async Task<Results<Ok<UpdateEmployeeResult>, ProblemHttpResult>> Update(
        Guid id,
        [FromBody] UpdateEmployeeRequest request,
        IRequestHandler<UpdateEmployeeInput, Result<UpdateEmployeeResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToInput(id), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> Delete(
        Guid id,
        IRequestHandler<DeleteEmployeeInput, Result<DeleteEmployeeResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteEmployeeInput(id), cancellationToken)).ToNoContent();
}

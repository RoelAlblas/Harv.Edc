using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Audit;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Audit;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Audit;

public static class AuditEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", List);
    }

    private static async Task<Results<Ok<ListAuditRecordsResult>, ProblemHttpResult>> List(
        [FromQuery] Guid? subjectId,
        [FromQuery] Guid? actorEmployeeId,
        IRequestHandler<ListAuditRecordsInput, Result<ListAuditRecordsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListAuditRecordsInput(subjectId, actorEmployeeId), cancellationToken)).ToOk();
}

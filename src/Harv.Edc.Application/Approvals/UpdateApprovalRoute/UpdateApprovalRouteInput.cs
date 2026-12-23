using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;

namespace Harv.Edc.Application.Approvals;

public sealed record UpdateApprovalRouteInput(
    Guid RouteId,
    Guid ProjectId,
    string Name,
    IReadOnlyList<ApprovalStepDefinition> Steps,
    Guid ActorUserId,
    Guid? OwnerId = null) : IRequest<Result<ApprovalRouteResult>>;

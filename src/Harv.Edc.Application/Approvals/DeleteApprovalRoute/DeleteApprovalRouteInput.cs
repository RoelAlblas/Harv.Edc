using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;

namespace Harv.Edc.Application.Approvals;

public sealed record DeleteApprovalRouteInput(Guid RouteId, Guid ProjectId, Guid ActorUserId) : IRequest<Result<DeleteApprovalRouteResult>>;

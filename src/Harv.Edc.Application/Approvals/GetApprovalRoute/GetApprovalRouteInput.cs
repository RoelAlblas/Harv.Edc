using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;

namespace Harv.Edc.Application.Approvals;

public sealed record GetApprovalRouteInput(Guid RouteId, Guid? ProjectId = null) : IRequest<Result<ApprovalRouteResult>>;

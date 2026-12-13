using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record GetRolePermissionInput(Guid Id) : IRequest<Result<GetRolePermissionResult>>;

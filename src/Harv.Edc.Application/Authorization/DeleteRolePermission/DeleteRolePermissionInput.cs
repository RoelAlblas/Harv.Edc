using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record DeleteRolePermissionInput(Guid Id) : IRequest<Result<DeleteRolePermissionResult>>;

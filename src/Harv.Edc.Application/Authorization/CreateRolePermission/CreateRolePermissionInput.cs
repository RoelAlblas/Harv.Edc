using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record CreateRolePermissionInput(Guid RoleId, Guid PermissionId) : IRequest<Result<CreateRolePermissionResult>>;

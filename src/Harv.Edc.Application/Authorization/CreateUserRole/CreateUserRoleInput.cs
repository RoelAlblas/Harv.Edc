using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record CreateUserRoleInput(Guid UserId, Guid RoleId) : IRequest<Result<CreateUserRoleResult>>;

using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record UpdateUserRoleInput(Guid Id, Guid UserId, Guid RoleId) : IRequest<Result<UpdateUserRoleResult>>;

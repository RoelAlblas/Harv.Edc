using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record UpdateRoleInput(Guid Id, string Name, string Description, bool IsSystemRole) : IRequest<Result<UpdateRoleResult>>;

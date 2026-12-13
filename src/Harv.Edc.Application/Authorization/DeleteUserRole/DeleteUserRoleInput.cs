using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record DeleteUserRoleInput(Guid Id) : IRequest<Result<DeleteUserRoleResult>>;

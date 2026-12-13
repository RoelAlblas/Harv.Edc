using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record GetUserRoleInput(Guid Id) : IRequest<Result<GetUserRoleResult>>;

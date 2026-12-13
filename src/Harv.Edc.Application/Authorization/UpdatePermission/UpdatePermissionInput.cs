using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record UpdatePermissionInput(Guid Id, string Key, string Description) : IRequest<Result<UpdatePermissionResult>>;

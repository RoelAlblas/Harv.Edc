using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record CreatePermissionInput(string Key, string Description) : IRequest<Result<CreatePermissionResult>>;

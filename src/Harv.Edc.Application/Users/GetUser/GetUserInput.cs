using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Users;

public sealed record GetUserInput(Guid Id) : IRequest<Result<GetUserResult>>;

using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Users;

public sealed record DeleteUserInput(Guid Id) : IRequest<Result<DeleteUserResult>>;

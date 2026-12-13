using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Users;

public sealed record CreateUserInput(string Username, string Email, string DisplayName) : IRequest<Result<CreateUserResult>>;

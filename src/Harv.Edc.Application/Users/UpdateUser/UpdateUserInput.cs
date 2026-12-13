using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Users;

public sealed record UpdateUserInput(Guid Id, string Username, string Email, string DisplayName, bool IsActive) : IRequest<Result<UpdateUserResult>>;

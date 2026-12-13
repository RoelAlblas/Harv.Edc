using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Auth;

public sealed record RequestLoginLinkInput(string Email) : IRequest<Result<RequestLoginLinkResult>>;

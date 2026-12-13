using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Auth;

public sealed record TokenRequest(string Token) : IRequest<Result<ExchangeLoginLinkResult>>;

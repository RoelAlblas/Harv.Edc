using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Distributions;

namespace Harv.Edc.Application.Distributions;

public sealed record ListDistributionsInput(Guid RevisionId) : IRequest<Result<ListDistributionsResult>>;

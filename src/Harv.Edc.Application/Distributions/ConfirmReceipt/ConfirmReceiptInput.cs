using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Distributions;

namespace Harv.Edc.Application.Distributions;

public sealed record ConfirmReceiptInput(Guid DistributionId, Guid ActorUserId) : IRequest<Result<DistributionResult>>;

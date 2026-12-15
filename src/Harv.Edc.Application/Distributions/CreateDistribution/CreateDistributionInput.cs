using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Distributions;

namespace Harv.Edc.Application.Distributions;

public sealed record CreateDistributionInput(
    Guid RevisionId,
    IReadOnlyList<Guid> RecipientEmployeeIds,
    string? Note,
    Guid ActorUserId) : IRequest<Result<DistributionResult>>;

using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;

namespace Harv.Edc.Application.Revisions;

public sealed record ReleaseRevisionInput(Guid Id, string Reason, Guid ActorUserId, DateTimeOffset? EffectiveDate = null) : IRequest<Result<RevisionResult>>;

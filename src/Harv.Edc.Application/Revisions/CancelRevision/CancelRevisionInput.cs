using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;

namespace Harv.Edc.Application.Revisions;

public sealed record CancelRevisionInput(Guid Id, Guid ActorUserId) : IRequest<Result<RevisionResult>>;

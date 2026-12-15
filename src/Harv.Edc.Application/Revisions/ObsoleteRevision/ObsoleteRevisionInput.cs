using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;

namespace Harv.Edc.Application.Revisions;

public sealed record ObsoleteRevisionInput(Guid Id, string Reason, Guid ActorUserId) : IRequest<Result<RevisionResult>>;

using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;

namespace Harv.Edc.Application.Revisions;

public sealed record CreateRevisionInput(Guid DocumentId, string RevisionNumber, string FileReference, Guid? OwnerId, Guid ActorUserId, string? ChangeReason = null)
    : IRequest<Result<RevisionResult>>;

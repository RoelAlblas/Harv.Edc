using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;

namespace Harv.Edc.Application.Revisions;

public sealed record PatchRevisionInput(Guid Id, string? RevisionNumber, string? FileReference, string? Metadata, Guid? OwnerId, Guid ActorUserId, string? ChangeReason = null)
    : IRequest<Result<RevisionResult>>;

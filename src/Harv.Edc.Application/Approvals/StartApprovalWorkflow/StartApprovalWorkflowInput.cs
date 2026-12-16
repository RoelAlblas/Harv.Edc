using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;

namespace Harv.Edc.Application.Approvals;

public sealed record StartApprovalWorkflowInput(
    Guid DocumentId,
    Guid RevisionId,
    Guid ActorUserId,
    Guid? RouteId = null,
    IReadOnlyList<ApprovalStepDefinition>? Steps = null,
    DateTimeOffset? DueDate = null) : IRequest<Result<ApprovalWorkflowResult>>;

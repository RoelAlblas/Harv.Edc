using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Approvals;

public sealed record StartApprovalWorkflowInput(
    SubjectType SubjectType,
    Guid SubjectId,
    Guid? ParentId,
    Guid ActorUserId,
    Guid? RouteId = null,
    IReadOnlyList<ApprovalStepDefinition>? Steps = null,
    DateTimeOffset? DueDate = null) : IRequest<Result<ApprovalWorkflowResult>>;

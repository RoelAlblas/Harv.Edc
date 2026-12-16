using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Approvals;

public sealed record ListApprovalWorkflowsInput(SubjectType SubjectType, Guid SubjectId, Guid? ParentId)
    : IRequest<Result<ListApprovalWorkflowsResult>>;

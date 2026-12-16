using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;

namespace Harv.Edc.Application.Approvals;

public sealed record ListApprovalWorkflowsInput(Guid DocumentId, Guid RevisionId) : IRequest<Result<ListApprovalWorkflowsResult>>;

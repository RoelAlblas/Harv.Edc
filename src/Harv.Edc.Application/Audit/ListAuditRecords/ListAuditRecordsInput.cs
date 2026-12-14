using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Audit;

namespace Harv.Edc.Application.Audit;

public sealed record ListAuditRecordsInput(Guid? SubjectId, Guid? ActorEmployeeId) : IRequest<Result<ListAuditRecordsResult>>;

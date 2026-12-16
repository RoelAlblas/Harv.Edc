using Harv.Edc.Domain.Approvals;

namespace Harv.Edc.Application.Approvals;

public sealed record ApprovalSubjectInfo(
    Guid SubjectId,
    Guid? ParentId,
    Guid? RouteId,
    Guid? ProjectId,
    Guid? OwnerId,
    Guid? SubjectOwnerId,
    Guid? RestrictedReviewerId);

public interface IApprovalSubject
{
    ApprovalSubjectType SubjectType { get; }

    Task<ApprovalSubjectInfo?> LoadAsync(Guid subjectId, CancellationToken cancellationToken);

    Task<Guid?> ResolveAssigneeAsync(
        ApprovalAssigneeKind kind,
        ApprovalSubjectInfo subject,
        Guid initiatorEmployeeId,
        CancellationToken cancellationToken);

    Task BeginAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken);

    Task ApproveAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken);

    Task ReturnAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken);

    Task TerminateAsync(Guid subjectId, string reason, Guid actorEmployeeId, CancellationToken cancellationToken);
}

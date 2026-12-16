using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Documents;

namespace Harv.Edc.Application.Approvals;

public sealed class RevisionApprovalSubject(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Revision> repositoryRevisions) : IApprovalSubject
{
    public ApprovalSubjectType SubjectType => ApprovalSubjectType.Revision;

    public async Task<ApprovalSubjectInfo?> LoadAsync(Guid subjectId, CancellationToken cancellationToken)
    {
        var revision = await repositoryRevisions.GetByIdAsync(subjectId, cancellationToken);
        if (revision is null)
            return null;

        var document = await repositoryDocuments.GetByIdAsync(revision.ControlledDocumentId, cancellationToken);
        return new ApprovalSubjectInfo(
            subjectId,
            document?.Id,
            document?.ApprovalRouteId,
            document?.ProjectId,
            document?.OwnerId,
            revision.OwnerId,
            document?.OwnerId);
    }

    public Task<Guid?> ResolveAssigneeAsync(
        ApprovalAssigneeKind kind,
        ApprovalSubjectInfo subject,
        Guid initiatorEmployeeId,
        CancellationToken cancellationToken) =>
        Task.FromResult(kind switch
        {
            ApprovalAssigneeKind.Initiator => initiatorEmployeeId,
            ApprovalAssigneeKind.DocumentOwner => subject.OwnerId,
            ApprovalAssigneeKind.RevisionOwner => subject.SubjectOwnerId,
            _ => (Guid?)null
        });

    public async Task BeginAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).StartReview(actorEmployeeId);

    public async Task ApproveAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).Approve(actorEmployeeId);

    public async Task ReturnAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).Reject(actorEmployeeId);

    public async Task TerminateAsync(Guid subjectId, string reason, Guid actorEmployeeId, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).Cancel(reason, actorEmployeeId);

    private async Task<Revision> RequireRevisionAsync(Guid subjectId, CancellationToken cancellationToken) =>
        await repositoryRevisions.GetByIdAsync(subjectId, cancellationToken)
            ?? throw new DomainException("The approval subject was not found.");
}

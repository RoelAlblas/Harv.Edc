using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Documents;

namespace Harv.Edc.Application.Reviews;

public sealed class RevisionReviewSubject(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Revision> repositoryRevisions) : IReviewSubject
{
    public SubjectType SubjectType => SubjectType.Revision;

    public async Task<ReviewSubjectInfo?> LoadAsync(Guid subjectId, CancellationToken cancellationToken)
    {
        var revision = await repositoryRevisions.GetByIdAsync(subjectId, cancellationToken);
        if (revision is null)
            return null;

        var document = await repositoryDocuments.GetByIdAsync(revision.ControlledDocumentId, cancellationToken);
        return new ReviewSubjectInfo(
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
        ReviewSubjectInfo subject,
        Guid initiatorEmployeeId,
        CancellationToken cancellationToken) =>
        Task.FromResult(kind switch
        {
            ApprovalAssigneeKind.Initiator => initiatorEmployeeId,
            ApprovalAssigneeKind.DocumentOwner => subject.OwnerId,
            ApprovalAssigneeKind.SubjectOwner => subject.SubjectOwnerId,
            _ => (Guid?)null
        });

    public async Task OnReviewStartedAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).StartReview(actorEmployeeId);

    public async Task OnDecisionSignedAsync(Guid subjectId, Guid actorEmployeeId, SignatureMeaning meaning, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).Sign(actorEmployeeId, meaning);

    public async Task OnReviewCompletedAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).Approve(actorEmployeeId);

    public async Task OnReviewRejectedAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).Reject(actorEmployeeId);

    public async Task OnWorkflowTerminatedAsync(Guid subjectId, string reason, Guid actorEmployeeId, CancellationToken cancellationToken) =>
        (await RequireRevisionAsync(subjectId, cancellationToken)).Cancel(reason, actorEmployeeId);

    private async Task<Revision> RequireRevisionAsync(Guid subjectId, CancellationToken cancellationToken) =>
        await repositoryRevisions.GetByIdAsync(subjectId, cancellationToken)
            ?? throw new DomainException("The review subject was not found.");
}

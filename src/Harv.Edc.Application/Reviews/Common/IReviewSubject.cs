using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Compliance;

namespace Harv.Edc.Application.Reviews;

public sealed record ReviewSubjectInfo(
    Guid SubjectId,
    Guid? ParentId,
    Guid? RouteId,
    Guid? ProjectId,
    Guid? OwnerId,
    Guid? SubjectOwnerId,
    Guid? RestrictedReviewerId);

/// <summary>
/// Subject-type adapter (ADR-054): encapsulates subject-specific loading, symbolic
/// assignee resolution and lifecycle transitions so reviews and approval workflows
/// stay subject-agnostic. Register one implementation per <see cref="SubjectType"/>.
/// </summary>
public interface IReviewSubject
{
    SubjectType SubjectType { get; }

    Task<ReviewSubjectInfo?> LoadAsync(Guid subjectId, CancellationToken cancellationToken);

    Task<Guid?> ResolveAssigneeAsync(
        ApprovalAssigneeKind kind,
        ReviewSubjectInfo subject,
        Guid initiatorEmployeeId,
        CancellationToken cancellationToken);

    /// <summary>Transitions the subject into its in-review state.</summary>
    Task OnReviewStartedAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken);

    /// <summary>Records the actor's signature for a submitted decision (ADR-047).</summary>
    Task OnDecisionSignedAsync(Guid subjectId, Guid actorEmployeeId, SignatureMeaning meaning, CancellationToken cancellationToken);

    /// <summary>Transitions the subject into its approved state.</summary>
    Task OnReviewCompletedAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken);

    /// <summary>Returns the subject to its pre-review state.</summary>
    Task OnReviewRejectedAsync(Guid subjectId, Guid actorEmployeeId, CancellationToken cancellationToken);

    /// <summary>Terminally closes the subject after a 'Terminate' rejection action.</summary>
    Task OnWorkflowTerminatedAsync(Guid subjectId, string reason, Guid actorEmployeeId, CancellationToken cancellationToken);
}

public static class ReviewSubjects
{
    public static IReviewSubject? Find(this IEnumerable<IReviewSubject> subjects, SubjectType type) =>
        subjects.FirstOrDefault(subject => subject.SubjectType == type);

    public static IReviewSubject Required(this IEnumerable<IReviewSubject> subjects, SubjectType type) =>
        subjects.Find(type) ?? throw new InvalidOperationException($"No review subject is registered for '{type}'.");
}

using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Domain.Documents;

public sealed class ControlledDocument : AggregateRoot
{
    private readonly List<Revision> _revisions = new();

    public string DocumentNumber { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Classification { get; private set; } = string.Empty;
    public string Origin { get; private set; } = "Internal";
    public DocumentStatus Status { get; private set; }
    public DateTimeOffset? NextReviewDate { get; private set; }
    public int? RetentionDays { get; private set; }
    public Guid? ApprovalRouteId { get; private set; }
    public Project Project { get; private set; } = null!;
    public Guid ProjectId { get; private set; }
    public Employee? Owner { get; private set; }
    public Guid? OwnerId { get; private set; }
    /// <summary>
    /// Revision membership is owned by this aggregate; lifecycle state lives on <see cref="Revision"/> itself (ADR-002).
    /// </summary>
    public IReadOnlyCollection<Revision> Revisions => _revisions;

    private ControlledDocument() { }

    public ControlledDocument(string documentNumber, string title, string classification, Project project, Employee? owner = null, Guid? actorEmployeeId = null, string? origin = null)
    {
        DocumentNumber = Required(documentNumber, "Document number");
        Title = Required(title, "Document title");
        Classification = RequireValidClassification(classification);
        if (!string.IsNullOrWhiteSpace(origin))
            Origin = origin.Trim();
        Project = project ?? throw new ArgumentNullException(nameof(project));
        ProjectId = project.Id;
        Owner = owner;
        OwnerId = owner?.Id;
        RaiseDomainEvent(new DocumentCreated(Id, actorEmployeeId));
    }

    public Revision AddRevision(string revisionNumber, string fileReference, Employee? owner = null, Guid? actorEmployeeId = null, string? changeReason = null)
    {
        if (Status == DocumentStatus.Withdrawn)
            throw new DomainException($"Cannot add revisions to a withdrawn document {DocumentNumber}.");
        if (Revisions.Any(r => r.RevisionNumber == revisionNumber))
            throw new DomainException($"Revision {revisionNumber} already exists for document {DocumentNumber}.");

        var revision = new Revision(Id, revisionNumber, fileReference, owner, changeReason);
        _revisions.Add(revision);
        RaiseDomainEvent(new RevisionCreated(revision.Id, Id, actorEmployeeId));
        return revision;
    }

    public void ReleaseRevision(Guid revisionId, string reason, Guid? actorEmployeeId = null, DateTimeOffset? effectiveDate = null)
    {
        var revision = Revisions.FirstOrDefault(candidate => candidate.Id == revisionId)
            ?? throw new DomainException("Revision does not belong to this document.");
        var superseded = Revisions.Where(candidate => candidate.Id != revisionId && candidate.Status == RevisionStatus.Released).ToList();
        revision.Release(reason, actorEmployeeId, effectiveDate);
        foreach (var other in superseded)
            other.Obsolete($"Superseded by released revision {revision.RevisionNumber}.", actorEmployeeId);
        if (superseded.LastOrDefault() is { } replaced)
            revision.MarkReplaces(replaced.Id);
    }

    public void RemoveRevision(Revision revision, Guid? actorEmployeeId = null)
    {
        ArgumentNullException.ThrowIfNull(revision);
        if (revision.Status is not (RevisionStatus.Draft or RevisionStatus.Rejected))
            throw new DomainException("Only draft or rejected revisions can be removed. Cancel the revision instead.");
        if (!_revisions.Remove(revision))
            throw new DomainException("Revision does not belong to this document.");
        RaiseDomainEvent(new RevisionDeleted(revision.Id, Id, revision.RevisionNumber, actorEmployeeId));
    }

    public void Patch(string? documentNumber, string? title, string? classification, Project? project = null, Employee? owner = null, Guid? actorEmployeeId = null, string? origin = null,
        DateTimeOffset? nextReviewDate = null, bool clearNextReviewDate = false, int? retentionDays = null, Guid? approvalRouteId = null, bool clearApprovalRoute = false)
    {
        var previous = (DocumentNumber, Title, Classification, Origin, ProjectId, OwnerId, NextReviewDate, RetentionDays, ApprovalRouteId);
        if (documentNumber is not null)
            DocumentNumber = Required(documentNumber, "Document number");
        if (title is not null)
            Title = Required(title, "Document title");
        if (classification is not null)
            Classification = RequireValidClassification(classification);
        if (!string.IsNullOrWhiteSpace(origin))
            Origin = origin.Trim();
        if (clearNextReviewDate)
            NextReviewDate = null;
        else if (nextReviewDate is { } reviewDate)
            NextReviewDate = reviewDate;
        if (retentionDays is { } days)
            RetentionDays = days <= 0 ? null : days;
        if (clearApprovalRoute)
            ApprovalRouteId = null;
        else if (approvalRouteId is { } routeId)
            ApprovalRouteId = routeId;
        if (project is not null)
        {
            Project = project;
            ProjectId = project.Id;
        }
        if (owner is not null)
        {
            Owner = owner;
            OwnerId = owner.Id;
        }
        if (previous != (DocumentNumber, Title, Classification, Origin, ProjectId, OwnerId, NextReviewDate, RetentionDays, ApprovalRouteId))
            RaiseDomainEvent(new DocumentUpdated(Id, actorEmployeeId,
                DocumentNumber, Title, Classification, Origin, ProjectId, OwnerId, NextReviewDate, RetentionDays, ApprovalRouteId,
                previous.DocumentNumber, previous.Title, previous.Classification, previous.Origin, previous.ProjectId, previous.OwnerId, previous.NextReviewDate, previous.RetentionDays, previous.ApprovalRouteId));
    }

    public void Withdraw(string? reason, Guid? actorEmployeeId = null)
    {
        if (Status == DocumentStatus.Withdrawn)
            throw new DomainException($"Document {DocumentNumber} is already withdrawn.");

        var from = Status;
        Status = DocumentStatus.Withdrawn;
        RaiseDomainEvent(new DocumentStatusChanged(Id, from, Status, string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(), actorEmployeeId));
    }

    public void Reactivate(string? reason, Guid? actorEmployeeId = null)
    {
        if (Status != DocumentStatus.Withdrawn)
            throw new DomainException($"Document {DocumentNumber} is not withdrawn.");

        var from = Status;
        Status = DocumentStatus.Active;
        RaiseDomainEvent(new DocumentStatusChanged(Id, from, Status, string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(), actorEmployeeId));
    }

    public Revision? GetActiveRevision()
    {
        return Revisions.FirstOrDefault(r => r.Status == RevisionStatus.Released);
    }

    public bool HasReleasedRevision()
    {
        return Revisions.Any(r => r.Status == RevisionStatus.Released);
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }

    private static string RequireValidClassification(string value)
    {
        var trimmed = Required(value, "Document classification");
        if (!DocumentClassifications.IsValid(trimmed))
            throw new DomainException($"Document classification must be one of: {string.Join(", ", DocumentClassifications.All)}.");

        return trimmed;
    }
}

using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Domain.Documents;

public sealed class ControlledDocument : AggregateRoot
{
    public string DocumentNumber { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Classification { get; private set; } = string.Empty;
    public Project Project { get; private set; } = null!;
    public Guid ProjectId { get; private set; }
    public Employee? Owner { get; private set; }
    public Guid? OwnerId { get; private set; }
    public List<Revision> Revisions { get; private set; } = new();

    private ControlledDocument() { }

    public ControlledDocument(string documentNumber, string title, string classification, Project project, Employee? owner = null, Guid? actorEmployeeId = null)
    {
        DocumentNumber = Required(documentNumber, "Document number");
        Title = Required(title, "Document title");
        Classification = Required(classification, "Document classification");
        Project = project ?? throw new ArgumentNullException(nameof(project));
        ProjectId = project.Id;
        Owner = owner;
        OwnerId = owner?.Id;
        RaiseDomainEvent(new DocumentCreated(Id, actorEmployeeId));
    }

    public Revision AddRevision(string revisionNumber, string fileReference, Employee? owner = null, Guid? actorEmployeeId = null)
    {
        if (Revisions.Any(r => r.RevisionNumber == revisionNumber))
            throw new DomainException($"Revision {revisionNumber} already exists for document {DocumentNumber}.");

        var revision = new Revision(Id, revisionNumber, fileReference, owner);
        Revisions.Add(revision);
        RaiseDomainEvent(new RevisionCreated(revision.Id, Id, actorEmployeeId));
        return revision;
    }

    public void ReleaseRevision(Guid revisionId, string reason, Guid? actorEmployeeId = null)
    {
        var revision = Revisions.FirstOrDefault(candidate => candidate.Id == revisionId)
            ?? throw new DomainException("Revision does not belong to this document.");
        revision.Release(reason, actorEmployeeId);
        foreach (var other in Revisions.Where(candidate => candidate.Id != revisionId && candidate.Status == RevisionStatus.Released))
            other.Obsolete($"Superseded by released revision {revision.RevisionNumber}.", actorEmployeeId);
    }

    public void RemoveRevision(Revision revision, Guid? actorEmployeeId = null)
    {
        ArgumentNullException.ThrowIfNull(revision);
        if (revision.Status != RevisionStatus.Draft)
            throw new DomainException("Only draft revisions can be removed. Cancel the revision instead.");
        if (!Revisions.Remove(revision))
            throw new DomainException("Revision does not belong to this document.");
        RaiseDomainEvent(new RevisionDeleted(revision.Id, Id, revision.RevisionNumber, actorEmployeeId));
    }

    public void Patch(string? documentNumber, string? title, string? classification, Project? project = null, Employee? owner = null, Guid? actorEmployeeId = null)
    {
        var previous = (DocumentNumber, Title, Classification, ProjectId, OwnerId);
        if (documentNumber is not null)
            DocumentNumber = Required(documentNumber, "Document number");
        if (title is not null)
            Title = Required(title, "Document title");
        if (classification is not null)
            Classification = Required(classification, "Document classification");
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
        if (previous != (DocumentNumber, Title, Classification, ProjectId, OwnerId))
            RaiseDomainEvent(new DocumentUpdated(Id, actorEmployeeId,
                DocumentNumber, Title, Classification, ProjectId, OwnerId,
                previous.DocumentNumber, previous.Title, previous.Classification, previous.ProjectId, previous.OwnerId));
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
}

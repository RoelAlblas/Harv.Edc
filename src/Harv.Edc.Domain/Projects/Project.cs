using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Domain.Projects;

public sealed class Project : AggregateRoot
{
    public string ProjectNumber { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public Employee? Owner { get; private set; }
    public Guid? OwnerId { get; private set; }

    private Project() { }

    public Project(string projectNumber, string name, string description, Employee? owner = null, Guid? actorEmployeeId = null)
    {
        ProjectNumber = Required(projectNumber, "Project number");
        Name = Required(name, "Project name");
        Description = Required(description, "Project description");
        Owner = owner;
        OwnerId = owner?.Id;
        RaiseDomainEvent(new ProjectCreated(Id, actorEmployeeId));
    }

    public void Update(string projectNumber, string name, string description, Guid? actorEmployeeId = null)
    {
        var previous = (ProjectNumber, Name, Description, OwnerId);
        ProjectNumber = Required(projectNumber, "Project number");
        Name = Required(name, "Project name");
        Description = Required(description, "Project description");
        RaiseUpdatedIfChanged(previous, actorEmployeeId);
    }

    public void Patch(string? projectNumber, string? name, string? description, Employee? owner = null, Guid? actorEmployeeId = null)
    {
        var previous = (ProjectNumber, Name, Description, OwnerId);
        if (projectNumber is not null)
            ProjectNumber = Required(projectNumber, "Project number");
        if (name is not null)
            Name = Required(name, "Project name");
        if (description is not null)
            Description = Required(description, "Project description");
        if (owner is not null)
        {
            Owner = owner;
            OwnerId = owner.Id;
        }
        RaiseUpdatedIfChanged(previous, actorEmployeeId);
    }

    public void MarkDeleted(Guid? actorEmployeeId = null) =>
        RaiseDomainEvent(new ProjectDeleted(Id, actorEmployeeId, ProjectNumber));

    private void RaiseUpdatedIfChanged(
        (string ProjectNumber, string Name, string Description, Guid? OwnerId) previous,
        Guid? actorEmployeeId)
    {
        if (previous != (ProjectNumber, Name, Description, OwnerId))
            RaiseDomainEvent(new ProjectUpdated(Id, actorEmployeeId,
                ProjectNumber, Name, Description, OwnerId,
                previous.ProjectNumber, previous.Name, previous.Description, previous.OwnerId));
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}

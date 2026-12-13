using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Projects;

public sealed class Project : AggregateRoot
{
    public string ProjectNumber { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    private Project() { }

    public Project(string projectNumber, string name, string description)
    {
        ProjectNumber = Required(projectNumber, "Project number");
        Name = Required(name, "Project name");
        Description = Required(description, "Project description");
        RaiseDomainEvent(new ProjectCreated(Id));
    }

    public void Update(string projectNumber, string name, string description)
    {
        ProjectNumber = Required(projectNumber, "Project number");
        Name = Required(name, "Project name");
        Description = Required(description, "Project description");
    }

    public void Patch(string? projectNumber, string? name, string? description)
    {
        if (projectNumber is not null)
            ProjectNumber = Required(projectNumber, "Project number");
        if (name is not null)
            Name = Required(name, "Project name");
        if (description is not null)
            Description = Required(description, "Project description");
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}

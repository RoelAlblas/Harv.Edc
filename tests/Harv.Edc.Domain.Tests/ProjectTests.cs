using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Domain.Tests;

public sealed class ProjectTests
{
    [Fact]
    public void Constructor_SetsValuesAndGeneratesId()
    {
        var project = new Project("PRJ-001", "EDC", "Electronic document control");

        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.Equal("PRJ-001", project.ProjectNumber);
        Assert.Equal("EDC", project.Name);
        Assert.Equal("Electronic document control", project.Description);
    }

    [Fact]
    public void Constructor_GeneratesDistinctIds()
    {
        var first = new Project("PRJ-001", "EDC", "First project");
        var second = new Project("PRJ-001", "EDC", "Second project");

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Constructor_TrimsStringValues()
    {
        var project = new Project(" PRJ-001 ", " EDC ", " Description ");

        Assert.Equal("PRJ-001", project.ProjectNumber);
        Assert.Equal("EDC", project.Name);
        Assert.Equal("Description", project.Description);
    }

    [Fact]
    public void Constructor_RejectsMissingRequiredValues()
    {
        Assert.Throws<DomainException>(() => new Project(" ", "EDC", "Description"));
        Assert.Throws<DomainException>(() => new Project("PRJ-001", " ", "Description"));
        Assert.Throws<DomainException>(() => new Project("PRJ-001", "EDC", " "));
    }
}

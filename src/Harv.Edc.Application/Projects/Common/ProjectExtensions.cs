using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Projects;

public static class ProjectExtensions
{
    public static Project ToProject(this CreateProjectInput input, Employee? owner = null, Guid? actorEmployeeId = null) =>
        new(input.ProjectNumber, input.Name, input.Description, owner, actorEmployeeId);

    public static GetProjectInput ToGetInput(this Guid id) => new(id);

    public static DeleteProjectInput ToDeleteInput(this Guid id) => new(id);

    public static void Patch(this Project project, PatchProjectInput input, Employee? owner = null) =>
        project.Patch(input.ProjectNumber, input.Name, input.Description, owner);
}


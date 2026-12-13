using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Projects;

public static class ProjectExtensions
{
    public static Project ToProject(this CreateProjectInput input) =>
        new(input.ProjectNumber, input.Name, input.Description);

    public static GetProjectInput ToGetInput(this Guid id) => new(id);

    public static DeleteProjectInput ToDeleteInput(this Guid id) => new(id);

    public static void Patch(this Project project, PatchProjectInput input) =>
        project.Patch(input.ProjectNumber, input.Name, input.Description);
}


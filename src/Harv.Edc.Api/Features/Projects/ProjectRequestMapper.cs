using Harv.Edc.Application.Projects;

namespace Harv.Edc.Api.Features.Projects;

public static class ProjectRequestMapper
{
    public static CreateProjectInput ToCreateInput(this CreateProjectRequest request, Guid actorUserId) =>
        new(request.ProjectNumber!, request.Name!, request.Description!, request.OwnerId, actorUserId);

    public static PatchProjectInput ToPatchInput(this ProjectPatchRequest request, Guid id) =>
        new(id, request.ProjectNumber, request.Name, request.Description, request.OwnerId);
}

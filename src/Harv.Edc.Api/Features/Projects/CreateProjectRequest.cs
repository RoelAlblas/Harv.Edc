using System.ComponentModel.DataAnnotations;
using Harv.Edc.Api.Features.Shared;

namespace Harv.Edc.Api.Features.Projects;

public sealed record CreateProjectRequest(
    [property: NonBlank(ErrorMessage = ProjectErrors.ProjectNumberRequired)] string? ProjectNumber,
    [property: NonBlank(ErrorMessage = ProjectErrors.NameRequired)] string? Name,
    [property: NonBlank(ErrorMessage = ProjectErrors.DescriptionRequired)] string? Description,
    Guid? OwnerId = null);

using System.ComponentModel.DataAnnotations;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Api.Localization;

namespace Harv.Edc.Api.Features.Projects;

public sealed record ProjectPatchRequest : IValidatableObject
{
    [NonBlank(allowNull: true, ErrorMessage = ProjectErrors.ProjectNumberRequired)]
    public string? ProjectNumber { get; init; }

    [NonBlank(allowNull: true, ErrorMessage = ProjectErrors.NameRequired)]
    public string? Name { get; init; }

    [NonBlank(allowNull: true, ErrorMessage = ProjectErrors.DescriptionRequired)]
    public string? Description { get; init; }

    public Guid? OwnerId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ProjectNumber is null && Name is null && Description is null && OwnerId is null)
            yield return new ValidationResult(ApiMessages.Translate("Provide at least one field to update."), ["body"]);
        if (OwnerId == Guid.Empty)
            yield return new ValidationResult(ApiMessages.Translate(ProjectErrors.OwnerRequired), [nameof(OwnerId)]);
    }
}

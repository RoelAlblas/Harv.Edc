using System.ComponentModel.DataAnnotations;
using Harv.Edc.Application.Distributions;

namespace Harv.Edc.Api.Features.Distributions;

public sealed record CreateDistributionRequest(
    [property: Required(ErrorMessage = "At least one recipient is required."), MinLength(1, ErrorMessage = "At least one recipient is required.")]
    IReadOnlyList<Guid> RecipientEmployeeIds,
    string? Note)
{
    public CreateDistributionInput ToInput(Guid revisionId, Guid actorUserId) =>
        new(revisionId, RecipientEmployeeIds, Note, actorUserId);
}

using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Projects;

public sealed record PatchProjectInput(Guid Id, string? ProjectNumber, string? Name, string? Description)
    : IRequest<Result<PatchProjectResult>>;

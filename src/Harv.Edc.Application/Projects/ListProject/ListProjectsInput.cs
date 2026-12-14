using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Projects;

public sealed record ListProjectsInput(string? ProjectNumber = null, Guid? OwnerId = null) : IRequest<Result<ListProjectsResult>>;

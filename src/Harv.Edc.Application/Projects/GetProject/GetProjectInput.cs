using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Projects;

public sealed record GetProjectInput(Guid Id) : IRequest<Result<GetProjectResult>>;

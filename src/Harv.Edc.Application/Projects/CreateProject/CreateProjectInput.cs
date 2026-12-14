using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Projects;

public sealed record CreateProjectInput(string ProjectNumber, string Name, string Description, Guid? OwnerId, Guid ActorUserId)
    : IRequest<Result<CreateProjectResult>>;

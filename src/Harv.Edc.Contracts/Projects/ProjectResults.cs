namespace Harv.Edc.Contracts;

public sealed record CreateProjectResult(Guid Id, string ProjectNumber, string Name, string Description, Guid? OwnerId);
public sealed record DeleteProjectResult(Guid Id);
public sealed record GetProjectResult(Guid Id, string ProjectNumber, string Name, string Description, Guid? OwnerId, string? OwnerDisplayName, Guid? OwnerUserId);
public sealed record ListProjectsResult(IReadOnlyList<ListProjectsResult.Item> Projects)
{
    public sealed record Item(Guid Id, string ProjectNumber, string Name, string Description, Guid? OwnerId, string? OwnerDisplayName);
}
public sealed record PatchProjectResult(Guid Id, string ProjectNumber, string Name, string Description, Guid? OwnerId);

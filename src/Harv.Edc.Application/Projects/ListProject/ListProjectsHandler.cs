using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Projects;

public sealed class ListProjectsHandler(
    IRepository<Project> repositoryProjects,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<ListProjectsInput, Result<ListProjectsResult>>
{
    public Task<Result<ListProjectsResult>> HandleAsync(
        ListProjectsInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListProjectsResult>(async () =>
        {
            Specification<Project>? specification = null;
            if (input.ProjectNumber is not null)
                specification = new ProjectNumberSpecification(input.ProjectNumber);
            if (input.OwnerId is { } ownerId)
                specification = specification?.And(new ProjectsByOwnerSpecification(ownerId)) ?? new ProjectsByOwnerSpecification(ownerId);

            var projects = specification is null
                ? await repositoryProjects.GetAllAsync(cancellationToken)
                : await repositoryProjects.FindAsync(specification, cancellationToken);

            var ownerIds = projects.Select(project => project.OwnerId).OfType<Guid>().ToArray();
            var ownerNames = ownerIds.Length > 0
                ? (await repositoryEmployees.FindAsync(new EntitiesByIdsSpecification<Employee>(ownerIds), cancellationToken))
                    .ToDictionary(employee => employee.Id, employee => employee.Name)
                : [];
            return Result<ListProjectsResult>.Ok(new ListProjectsResult(projects.Select(project =>
                new ListProjectsResult.Item(project.Id, project.ProjectNumber, project.Name, project.Description, project.OwnerId,
                    project.OwnerId is { } id && ownerNames.TryGetValue(id, out var name) ? name : null)).ToArray()));
        });
}

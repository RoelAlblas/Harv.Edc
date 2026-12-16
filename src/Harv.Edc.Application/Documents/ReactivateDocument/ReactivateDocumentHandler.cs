using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Documents;

public sealed class ReactivateDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Project> repositoryProjects,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ReactivateDocumentInput, Result<DocumentResult>>
{
    public Task<Result<DocumentResult>> HandleAsync(
        ReactivateDocumentInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DocumentResult>(async () =>
        {
            var document = await repositoryDocuments.GetByIdAsync(input.Id, cancellationToken);
            if (document is null)
                return Result<DocumentResult>.NotFound();

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            document.Reactivate(input.Reason, actor?.Id);
            await repositoryDocuments.UpdateAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                DocumentResultMapper.EmployeeIds(document), cancellationToken);
            var owner = document.OwnerId is { } ownerId ? employees.GetValueOrDefault(ownerId) : null;
            var project = await repositoryProjects.GetByIdAsync(document.ProjectId, cancellationToken);
            return Result<DocumentResult>.Ok(DocumentResultMapper.Map(document, project, owner, employees));
        });
}

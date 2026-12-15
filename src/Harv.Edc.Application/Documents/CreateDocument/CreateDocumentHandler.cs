using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Documents;

public sealed class CreateDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Project> repositoryProjects,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<CreateDocumentInput> validator)
    : IRequestHandler<CreateDocumentInput, Result<CreateDocumentResult>>
{
    public Task<Result<CreateDocumentResult>> HandleAsync(
        CreateDocumentInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<CreateDocumentResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var project = await repositoryProjects.GetByIdAsync(input.ProjectId, cancellationToken);
            if (project is null)
                return Result<CreateDocumentResult>.NotFound();

            Employee? owner = null;
            if (input.OwnerId is { } ownerId)
            {
                owner = await repositoryEmployees.GetByIdAsync(ownerId, cancellationToken);
                if (owner is null)
                    return Result<CreateDocumentResult>.NotFound();
            }

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            var document = new ControlledDocument(input.DocumentNumber, input.Title, input.Classification, project, owner, actor?.Id, input.Origin);
            await repositoryDocuments.AddAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<CreateDocumentResult>.Ok(new CreateDocumentResult(document.Id, document.DocumentNumber, document.Title, document.Classification, document.Origin, document.ProjectId, document.OwnerId));
        });
}

using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Validation;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Documents;

public sealed class ListDocumentsHandler(
    IPagedReader<ControlledDocument> documents,
    IRepository<Employee> repositoryEmployees,
    IValidator<ListDocumentsInput> validator)
    : IRequestHandler<ListDocumentsInput, Result<ListDocumentsResult>>
{
    public Task<Result<ListDocumentsResult>> HandleAsync(
        ListDocumentsInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListDocumentsResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            Specification<ControlledDocument>? specification = null;
            if (input.ProjectId.HasValue)
                specification = new DocumentByProjectSpecification(input.ProjectId.Value);
            if (input.OwnerId is { } ownerId)
                specification = specification?.And(new DocumentsByOwnerSpecification(ownerId)) ?? new DocumentsByOwnerSpecification(ownerId);
            if (input.ApprovalRouteId is { } routeId)
                specification = specification?.And(new DocumentsByApprovalRouteSpecification(routeId)) ?? new DocumentsByApprovalRouteSpecification(routeId);
            if (input.Search?.Trim() is { Length: > 0 } term)
                specification = specification?.And(new DocumentsSearchSpecification(term)) ?? new DocumentsSearchSpecification(term);

            var page = await documents.ReadPageAsync(
                specification,
                query => input.SortBy?.ToLowerInvariant() switch
                {
                    "title" => query.SortBy(document => document.Title, input.Descending),
                    "classification" => query.SortBy(document => document.Classification, input.Descending),
                    "projectnumber" => query.SortBy(document => document.Project.ProjectNumber, input.Descending),
                    "ownerdisplayname" => query.SortBy(document => document.Owner!.Name, input.Descending),
                    "revisioncount" => query.SortBy(document => document.Revisions.Count(), input.Descending),
                    _ => query.SortBy(document => document.DocumentNumber, input.Descending)
                },
                input.Page,
                input.PageSize,
                cancellationToken);

            var ownerIds = page.Items.Select(document => document.OwnerId).OfType<Guid>().ToArray();
            var ownerNames = ownerIds.Length > 0
                ? (await repositoryEmployees.FindAsync(new EntitiesByIdsSpecification<Employee>(ownerIds), cancellationToken))
                    .ToDictionary(employee => employee.Id, employee => employee.Name)
                : [];
            var results = page.Items.Select(d => new ListDocumentsResult.Item(
                d.Id,
                d.DocumentNumber,
                d.Title,
                d.Classification,
                d.Origin,
                d.ProjectId,
                d.Project.ProjectNumber,
                d.Project.Name,
                d.Revisions.Count,
                d.OwnerId,
                d.OwnerId is { } id && ownerNames.TryGetValue(id, out var name) ? name : null,
                d.Status.ToString(),
                d.NextReviewDate,
                d.RetentionDays,
                d.ApprovalRouteId)).ToArray();

            return Result<ListDocumentsResult>.Ok(new ListDocumentsResult(results, page.TotalCount, input.Page, input.PageSize));
        });
}

public sealed class ListDocumentsInputValidator : PagedInputValidator<ListDocumentsInput>
{
    private static readonly string[] SortKeys =
        ["documentnumber", "title", "classification", "projectnumber", "ownerdisplayname", "revisioncount"];

    public ListDocumentsInputValidator()
    {
        RuleFor(input => input.SortBy!).Must(sort => SortKeys.Contains(sort.ToLowerInvariant()))
            .When(input => input.SortBy is not null).WithMessage("Sort field is not supported.");
        RuleFor(input => input.Search!).MaximumLength(100).When(input => input.Search is not null)
            .WithMessage("Search text is too long.");
    }
}

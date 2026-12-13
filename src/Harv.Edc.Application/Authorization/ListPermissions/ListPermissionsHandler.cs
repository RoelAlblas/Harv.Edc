using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Validation;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class ListPermissionsHandler(IPagedReader<Permission> permissions, FluentValidation.IValidator<ListPermissionsInput> validator)
    : IRequestHandler<ListPermissionsInput, Result<ListPermissionsResult>>
{
    public Task<Result<ListPermissionsResult>> HandleAsync(ListPermissionsInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListPermissionsResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var term = input.Search?.Trim();
            var page = await permissions.ReadPageAsync(
                string.IsNullOrEmpty(term) ? null : new PermissionSearchSpecification(term),
                query => input.SortBy?.ToLowerInvariant() == "description"
                    ? query.SortBy(permission => permission.Description, input.Descending)
                    : query.SortBy(permission => permission.Key, input.Descending),
                input.Page,
                input.PageSize,
                cancellationToken);
            return Result<ListPermissionsResult>.Ok(new ListPermissionsResult(page.Items.Select(permission =>
                new ListPermissionsResult.Item(permission.Id, permission.Key, permission.Description, permission.CreatedAtUtc)).ToArray(),
                page.TotalCount, input.Page, input.PageSize));
        });
}

public sealed class ListPermissionsInputValidator : PagedInputValidator<ListPermissionsInput>
{
    private static readonly string[] SortKeys = ["key", "description"];

    public ListPermissionsInputValidator()
    {
        RuleFor(input => input.SortBy!).Must(sort => SortKeys.Contains(sort.ToLowerInvariant()))
            .When(input => input.SortBy is not null).WithMessage("Sort field is not supported.");
        RuleFor(input => input.Search!).MaximumLength(100).When(input => input.Search is not null)
            .WithMessage("Search text is too long.");
    }
}

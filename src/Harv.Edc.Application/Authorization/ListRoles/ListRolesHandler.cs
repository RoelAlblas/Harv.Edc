using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Validation;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class ListRolesHandler(IPagedReader<Role> roles, FluentValidation.IValidator<ListRolesInput> validator)
    : IRequestHandler<ListRolesInput, Result<ListRolesResult>>
{
    public Task<Result<ListRolesResult>> HandleAsync(ListRolesInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListRolesResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var term = input.Search?.Trim();
            var page = await roles.ReadPageAsync(
                string.IsNullOrEmpty(term) ? null : new RoleSearchSpecification(term),
                query => input.SortBy?.ToLowerInvariant() == "description"
                    ? query.SortBy(role => role.Description, input.Descending)
                    : query.SortBy(role => role.Name, input.Descending),
                input.Page,
                input.PageSize,
                cancellationToken);
            return Result<ListRolesResult>.Ok(new ListRolesResult(page.Items.Select(role =>
                new ListRolesResult.Item(role.Id, role.Name, role.Description, role.IsSystemRole, role.CreatedAtUtc)).ToArray(),
                page.TotalCount, input.Page, input.PageSize));
        });
}

public sealed class ListRolesInputValidator : PagedInputValidator<ListRolesInput>
{
    private static readonly string[] SortKeys = ["name", "description"];

    public ListRolesInputValidator()
    {
        RuleFor(input => input.SortBy!).Must(sort => SortKeys.Contains(sort.ToLowerInvariant()))
            .When(input => input.SortBy is not null).WithMessage("Sort field is not supported.");
        RuleFor(input => input.Search!).MaximumLength(100).When(input => input.Search is not null)
            .WithMessage("Search text is too long.");
    }
}

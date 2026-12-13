using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Validation;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Users;

public sealed class ListUsersHandler(IPagedReader<User> users, FluentValidation.IValidator<ListUsersInput> validator)
    : IRequestHandler<ListUsersInput, Result<ListUsersResult>>
{
    public Task<Result<ListUsersResult>> HandleAsync(ListUsersInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListUsersResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var term = input.Search?.Trim();
            var page = await users.ReadPageAsync(
                string.IsNullOrEmpty(term) ? null : new UserSearchSpecification(term),
                query => input.SortBy?.ToLowerInvariant() switch
                {
                    "email" => query.SortBy(user => user.Email, input.Descending),
                    "username" => query.SortBy(user => user.Username, input.Descending),
                    _ => query.SortBy(user => user.DisplayName, input.Descending)
                },
                input.Page,
                input.PageSize,
                cancellationToken);
            return Result<ListUsersResult>.Ok(new ListUsersResult(page.Items.Select(user =>
                new ListUsersResult.Item(user.Id, user.Username, user.Email, user.DisplayName, user.IsActive, user.CreatedAtUtc)).ToArray(),
                page.TotalCount, input.Page, input.PageSize));
        });
}

public sealed class ListUsersInputValidator : PagedInputValidator<ListUsersInput>
{
    private static readonly string[] SortKeys = ["displayname", "email", "username"];

    public ListUsersInputValidator()
    {
        RuleFor(input => input.SortBy!).Must(sort => SortKeys.Contains(sort.ToLowerInvariant()))
            .When(input => input.SortBy is not null).WithMessage("Sort field is not supported.");
        RuleFor(input => input.Search!).MaximumLength(100).When(input => input.Search is not null)
            .WithMessage("Search text is too long.");
    }
}

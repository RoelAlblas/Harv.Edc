using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Validation;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class ListUserRolesHandler(IPagedReader<UserRole> assignments, FluentValidation.IValidator<ListUserRolesInput> validator)
    : IRequestHandler<ListUserRolesInput, Result<ListUserRolesResult>>
{
    public Task<Result<ListUserRolesResult>> HandleAsync(ListUserRolesInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListUserRolesResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var page = await assignments.ReadPageAsync(null, query => query.SortBy(assignment => assignment.AssignedAtUtc, false), input.Page, input.PageSize, cancellationToken);
            return Result<ListUserRolesResult>.Ok(new ListUserRolesResult(page.Items.Select(assignment =>
                new ListUserRolesResult.Item(assignment.Id, assignment.UserId, assignment.RoleId, assignment.AssignedAtUtc)).ToArray(),
                page.TotalCount, input.Page, input.PageSize));
        });
}

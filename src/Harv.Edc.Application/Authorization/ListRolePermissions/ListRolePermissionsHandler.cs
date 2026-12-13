using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Application.Validation;
using Harv.Edc.Domain.Authorization;

namespace Harv.Edc.Application.Authorization;

public sealed class ListRolePermissionsHandler(IPagedReader<RolePermission> assignments, FluentValidation.IValidator<ListRolePermissionsInput> validator)
    : IRequestHandler<ListRolePermissionsInput, Result<ListRolePermissionsResult>>
{
    public Task<Result<ListRolePermissionsResult>> HandleAsync(ListRolePermissionsInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListRolePermissionsResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;
            var page = await assignments.ReadPageAsync(null, query => query.SortBy(assignment => assignment.GrantedAtUtc, false), input.Page, input.PageSize, cancellationToken);
            return Result<ListRolePermissionsResult>.Ok(new ListRolePermissionsResult(page.Items.Select(assignment =>
                new ListRolePermissionsResult.Item(assignment.Id, assignment.RoleId, assignment.PermissionId, assignment.GrantedAtUtc)).ToArray(),
                page.TotalCount, input.Page, input.PageSize));
        });
}

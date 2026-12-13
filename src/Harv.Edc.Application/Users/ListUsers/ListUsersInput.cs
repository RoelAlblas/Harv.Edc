using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Users;

public sealed record ListUsersInput(
    int Page = 1,
    int PageSize = PagingDefaults.PageSize,
    string? Search = null,
    string? SortBy = null,
    bool Descending = false) : IRequest<Result<ListUsersResult>>, IPagedInput;

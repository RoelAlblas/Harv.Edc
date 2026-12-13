using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record ListPermissionsInput(
    int Page = 1,
    int PageSize = PagingDefaults.PageSize,
    string? Search = null,
    string? SortBy = null,
    bool Descending = false) : IRequest<Result<ListPermissionsResult>>, IPagedInput;

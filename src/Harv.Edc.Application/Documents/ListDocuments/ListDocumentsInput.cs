using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;

namespace Harv.Edc.Application.Documents;

public sealed record ListDocumentsInput(
    int Page = 1,
    int PageSize = PagingDefaults.PageSize,
    string? Search = null,
    string? SortBy = null,
    bool Descending = false,
    Guid? ProjectId = null,
    Guid? OwnerId = null,
    Guid? ApprovalRouteId = null) : IRequest<Result<ListDocumentsResult>>, IPagedInput;

using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Authorization;

public sealed record ListUserRolesInput(int Page = 1, int PageSize = PagingDefaults.PageSize)
    : IRequest<Result<ListUserRolesResult>>, IPagedInput;

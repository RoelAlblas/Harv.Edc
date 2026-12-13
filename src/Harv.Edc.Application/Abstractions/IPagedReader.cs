using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Abstractions;

public static class PagingDefaults
{
    public const int PageSize = 25;
    public const int MaxPageSize = 100;
}

public interface IPagedInput
{
    int Page { get; }
    int PageSize { get; }
}

public sealed record PagedItems<T>(IReadOnlyList<T> Items, int TotalCount);

public interface IPagedReader<T> where T : Entity
{
    Task<PagedItems<T>> ReadPageAsync(
        ISpecification<T>? filter,
        Func<IQueryable<T>, IOrderedQueryable<T>> order,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

public static class PagedQueryExtensions
{
    // The Id tie-breaker keeps page boundaries stable when the sort key has duplicates.
    public static IOrderedQueryable<T> SortBy<T, TKey>(this IQueryable<T> query, System.Linq.Expressions.Expression<Func<T, TKey>> key, bool descending)
        where T : Entity =>
        (descending ? query.OrderByDescending(key) : query.OrderBy(key)).ThenBy(entity => entity.Id);
}

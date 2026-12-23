using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Specifications;
using Microsoft.EntityFrameworkCore;

namespace Harv.Edc.Infrastructure.Persistence;

public sealed class GenericRepository<T>(EdcDbContext dbContext) : IRepository<T>, IPagedReader<T>
    where T : Entity
{
    private readonly DbSet<T> _entities = dbContext.Set<T>();

    public async Task<PagedItems<T>> ReadPageAsync(
        ISpecification<T>? filter,
        Func<IQueryable<T>, IOrderedQueryable<T>> order,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _entities.AsNoTracking();
        if (filter is not null)
            query = query.Where(filter.ToExpression());

        var total = await query.CountAsync(cancellationToken);
        var items = await order(query).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedItems<T>(items, total);
    }

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _entities.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _entities.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<T>> FindAsync(
        ISpecification<T> specification,
        CancellationToken cancellationToken = default) =>
        await _entities
            .AsNoTracking()
            .Where(specification.ToExpression())
            .ToListAsync(cancellationToken);

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        await _entities.AddAsync(entity, cancellationToken);

    /// <summary>
    /// Marks only the aggregate root as modified. <see cref="DbSet{T}.Update"/> cascades to reachable
    /// untracked entities and would silently mark detached children (e.g. revisions) modified;
    /// actual changes on tracked children are picked up by change detection on SaveChanges.
    /// </summary>
    public Task UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        var entry = dbContext.Entry(entity);
        if (entry.State == EntityState.Detached)
            entry.State = EntityState.Modified;
        return Task.CompletedTask;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return false;

        _entities.Remove(entity);
        return true;
    }
}

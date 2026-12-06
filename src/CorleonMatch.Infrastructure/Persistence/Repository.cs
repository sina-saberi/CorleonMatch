using System.Linq.Expressions;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Persistence;

public sealed class Repository<TEntity>(ApplicationDbContext context) : IRepository<TEntity> where TEntity : class
{
    private DbSet<TEntity> Entities => context.Set<TEntity>();

    public async Task<TEntity?> FindAsync(object[] keyValues, CancellationToken cancellationToken = default) =>
        await Entities.FindAsync(keyValues, cancellationToken);

    public async Task<IReadOnlyList<TResult>> ListAsync<TResult>(
        Expression<Func<TEntity, bool>> predicate,
        Expression<Func<TEntity, TResult>> selector,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(take);
        return await orderBy(Entities.AsNoTracking().Where(predicate))
            .Skip(skip).Take(take).Select(selector).ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) =>
        Entities.CountAsync(predicate, cancellationToken);

    public void Add(TEntity entity) => Entities.Add(entity);
    public void Update(TEntity entity) => Entities.Update(entity);
    public void Remove(TEntity entity) => Entities.Remove(entity);
}

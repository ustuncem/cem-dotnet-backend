using System.Linq.Expressions;
using CemBackend.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace CemBackend.Infrastructure.Repositories;

internal abstract class Repository<T>(ApplicationDbContext context) : IRepository<T> where T : Entity
{
    private readonly DbSet<T> entities = context.Set<T>();

    public Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        entities.SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public Task<Guid?> FindIdAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) =>
        entities.Where(predicate).OrderBy(entity => entity.Id)
            .Select(entity => (Guid?)entity.Id).FirstOrDefaultAsync(cancellationToken);

    public void Add(T entity) => entities.Add(entity);

    public void Update(T entity) => entities.Update(entity);

    public void Delete(T entity, DateTime utcNow)
    {
        entities.Attach(entity);
        entity.Delete(utcNow);
    }

    public void HardDelete(T entity) => entities.Remove(entity);
}

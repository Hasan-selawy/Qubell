using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;
public abstract class Repository<T>(QubellDbContext db) : IRepository<T> where T : class
{
    public void Add(T entity) => db.Set<T>().Add(entity);
    public void Remove(T entity) => db.Set<T>().Remove(entity);
}

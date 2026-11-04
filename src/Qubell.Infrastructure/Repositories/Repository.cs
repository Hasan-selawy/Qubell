using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public abstract class Repository<T>(QubellDbContext db) : IRepository<T> where T : class
{
    protected QubellDbContext Db { get; } = db;
    public void Add(T entity) => Db.Set<T>().Add(entity);
    public void Remove(T entity) => Db.Set<T>().Remove(entity);
}

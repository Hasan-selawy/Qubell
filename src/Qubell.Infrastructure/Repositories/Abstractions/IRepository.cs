namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IRepository<T> where T : class
{
    void Add(T entity);
    void Remove(T entity);
}

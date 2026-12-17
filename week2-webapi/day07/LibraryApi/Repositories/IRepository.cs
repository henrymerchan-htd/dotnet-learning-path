using LibraryApi.Models;

namespace LibraryApi.Repositories;

public interface IRepository<T> where T : class, IEntity
{
    IReadOnlyList<T> GetAll();

    T? GetById(int id);

    T Add(T entity);

    bool Update(T entity);

    bool Delete(int id);
}

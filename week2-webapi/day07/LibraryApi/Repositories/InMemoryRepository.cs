using LibraryApi.Models;

namespace LibraryApi.Repositories;

// Stores items in a Dictionary (Id → item). Registered as a Singleton, so ONE instance is
// shared by every request at the same time: the lock lets only one request in at a time.
public class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    private readonly Dictionary<int, T> _items = new();   // our "table"
    private readonly Lock _lock = new();                  // like a single bathroom key
    private int _nextId = 1;

    public IReadOnlyList<T> GetAll()
    {
        lock (_lock)
        {
            return _items.Values.ToList();
        }
    }

    public T? GetById(int id)
    {
        lock (_lock)
        {
            return _items.GetValueOrDefault(id);
        }
    }

    public T Add(T entity)
    {
        lock (_lock)
        {
            entity.Id = _nextId++;
            _items[entity.Id] = entity;
            return entity;
        }
    }

    public bool Update(T entity)
    {
        lock (_lock)
        {
            if (!_items.ContainsKey(entity.Id))
            {
                return false;
            }

            _items[entity.Id] = entity;
            return true;
        }
    }

    public bool Delete(int id)
    {
        lock (_lock)
        {
            return _items.Remove(id);
        }
    }
}

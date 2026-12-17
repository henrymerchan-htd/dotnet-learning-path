using LibraryApi.Models;

namespace LibraryApi.Repositories;

// Day 8: every method is now async (it talks to a real database, so it waits on I/O).
// Task<T> is C#'s Promise<T>. The CancellationToken lets ASP.NET Core cancel the SQL query
// if the client disconnects (like an AbortSignal in fetch).
public interface IRepository<T> where T : class, IEntity
{
    // Paging happens in SQL (OFFSET/FETCH), so we never load the whole table.
    Task<(IReadOnlyList<T> Items, int TotalCount)> GetPageAsync(int skip, int take, CancellationToken cancellationToken = default);

    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(T entity, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

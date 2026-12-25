using System.Linq.Expressions;
using Library.Application.Dtos;
using Library.Domain.Entities;

namespace Library.Application.Abstractions;

// Every method is async (it talks to a real database, so it waits on I/O).
// Task<T> is C#'s Promise<T>. The CancellationToken lets ASP.NET Core cancel the SQL query
// if the client disconnects (like an AbortSignal in fetch).
public interface IRepository<T> where T : class, IEntity
{
    // Day 9: READS WITH PROJECTION. The caller says what shape it wants (TResult, e.g. BookResponse)
    // and the database returns only those columns. Paging happens in SQL (OFFSET/FETCH).
    Task<(IReadOnlyList<TResult> Items, int TotalCount)> GetPageAsync<TResult>(
        int skip, int take, Expression<Func<T, TResult>> selector, CancellationToken cancellationToken = default);

    Task<TResult?> GetByIdAsync<TResult>(
        int id, Expression<Func<T, TResult>> selector, CancellationToken cancellationToken = default);

    // ENTITY reads: used when we need the real, tracked entity to CHANGE it (update, delete, rules).
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Day 9 Step 8: "is there at least one row that matches?" → SELECT CASE WHEN EXISTS (...)
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(T entity, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

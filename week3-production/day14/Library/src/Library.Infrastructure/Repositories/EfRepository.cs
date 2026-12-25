using System.Linq.Expressions;
using Library.Infrastructure.Data;
using Library.Application.Abstractions;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library.Infrastructure.Repositories;

// Generic repository backed by EF Core. Replaces Day 7's InMemoryRepository.
// Day 11: the INTERFACE (IRepository<T>) is in Application; this IMPLEMENTATION is here.
// Registered as SCOPED because it holds a DbContext, which is Scoped (one per request).
// No lock needed: each request gets its own repository and its own DbContext.
public class EfRepository<T> : IRepository<T> where T : class, IEntity
{
    private readonly LibraryDbContext _db;
    private readonly DbSet<T> _set;   // the table for T (for Book: db.Books)

    public EfRepository(LibraryDbContext db)
    {
        _db = db;
        _set = db.Set<T>();
    }

    public async Task<(IReadOnlyList<TResult> Items, int TotalCount)> GetPageAsync<TResult>(
        int skip, int take, Expression<Func<T, TResult>> selector, CancellationToken cancellationToken = default)
    {
        // SELECT COUNT(*) FROM Books
        int totalCount = await _set.CountAsync(cancellationToken);

        // SELECT <only the columns the selector uses> FROM Books
        // ORDER BY Id OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
        // No AsNoTracking needed: a projection returns DTOs, not entities, so nothing is tracked.
        List<TResult> items = await _set
            .OrderBy(entity => entity.Id)
            .Skip(skip)
            .Take(take)
            .Select(selector)                  // Day 9: the projection (entity → DTO), done IN SQL
            .ToListAsync(cancellationToken);   // the SQL runs HERE (nothing runs before this line)

        return (items, totalCount);
    }

    public async Task<TResult?> GetByIdAsync<TResult>(
        int id, Expression<Func<T, TResult>> selector, CancellationToken cancellationToken = default)
    {
        // SELECT TOP(1) <selected columns> FROM Books WHERE Id = @id
        return await _set
            .Where(entity => entity.Id == id)
            .Select(selector)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // FindAsync looks in the change tracker first; only if not found does it query:
        // SELECT TOP(1) ... FROM Books WHERE Id = @id
        return await _set.FindAsync([id], cancellationToken);
    }

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        // SELECT CASE WHEN EXISTS (SELECT 1 FROM Loans WHERE BookId = @id) THEN 1 ELSE 0 END
        // EXISTS stops at the first match: cheaper than COUNT(*) > 0.
        return _set.AnyAsync(predicate, cancellationToken);
    }

    public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        _set.Add(entity);                              // tracked as "Added" (no SQL yet)
        await _db.SaveChangesAsync(cancellationToken); // INSERT ...; the database generates the Id
        return entity;                                 // EF copied the new Id into entity.Id
    }

    public async Task<bool> UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        T? existing = await _set.FindAsync([entity.Id], cancellationToken);

        if (existing is null)
        {
            return false;
        }

        // Copy the incoming values onto the tracked entity. EF compares old vs new values
        // and the UPDATE only includes the columns that actually changed.
        _db.Entry(existing).CurrentValues.SetValues(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        T? existing = await _set.FindAsync([id], cancellationToken);

        if (existing is null)
        {
            return false;
        }

        _set.Remove(existing);                         // tracked as "Deleted"
        await _db.SaveChangesAsync(cancellationToken); // DELETE FROM Books WHERE Id = @id
        return true;
    }
}

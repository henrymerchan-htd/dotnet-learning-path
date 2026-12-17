using LibraryApi.Models;

namespace LibraryApi.Services;

// Day 8: async all the way down (controller → service → repository → database).
public interface IBookService
{
    Task<PagedResult<Book>> GetPageAsync(int page, int? pageSize, CancellationToken cancellationToken = default);

    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Book> CreateAsync(Book book, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(int id, Book book, CancellationToken cancellationToken = default);

    Task<DeleteBookResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

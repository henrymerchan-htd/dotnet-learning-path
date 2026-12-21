using LibraryApi.Dtos;
using LibraryApi.Models;

namespace LibraryApi.Services;

// Async all the way down (controller → service → repository → database).
// Day 9: reads return DTOs (BookResponse), never the Book entity.
public interface IBookService
{
    Task<PagedResult<BookResponse>> GetPageAsync(int page, int? pageSize, CancellationToken cancellationToken = default);

    Task<BookResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<BookResponse> CreateAsync(Book book, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(int id, Book book, CancellationToken cancellationToken = default);

    Task<DeleteBookResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

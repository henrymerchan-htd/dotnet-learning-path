using Library.Application.Common;
using Library.Application.Dtos;
using Library.Domain.Entities;

namespace Library.Application.Services;

// Async all the way down (controller → service → repository → database).
// Day 9: reads return DTOs (BookResponse), never the Book entity.
// Day 10: writes take request DTOs (CreateBookRequest / UpdateBookRequest), never the Book entity.
public interface IBookService
{
    Task<PagedResult<BookResponse>> GetPageAsync(int page, int? pageSize, CancellationToken cancellationToken = default);

    Task<BookResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<BookResponse> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(int id, UpdateBookRequest request, CancellationToken cancellationToken = default);

    Task<DeleteBookResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

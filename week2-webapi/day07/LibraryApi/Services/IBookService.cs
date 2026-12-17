using LibraryApi.Models;

namespace LibraryApi.Services;

public interface IBookService
{
    PagedResult<Book> GetPage(int page, int? pageSize);

    Book? GetById(int id);

    Book Create(Book book);

    bool Update(int id, Book book);

    DeleteBookResult Delete(int id);
}

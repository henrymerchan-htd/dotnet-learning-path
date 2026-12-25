using System.Linq.Expressions;
using Library.Domain.Entities;

namespace Library.Application.Dtos;

// RESPONSE DTO: the shape the API returns for a book. Only what the client should see:
// no navigation properties (Loans, Genres), so no more "loans": [] in the JSON.
// A record (Day 2): immutable, one line, built-in equality. Perfect for data that only travels.
public record BookResponse(int Id, string Title, string Author, int Year, bool IsAvailable)
{
    // PROJECTION: how to build a BookResponse from a Book, written as an EXPRESSION.
    // Expression<Func<...>> is the lambda as DATA (a tree EF can read), not compiled code,
    // so EF can translate it into SQL: SELECT Id, Title, Author, Year, IsAvailable FROM Books.
    public static readonly Expression<Func<Book, BookResponse>> Projection =
        book => new BookResponse(book.Id, book.Title, book.Author, book.Year, book.IsAvailable);

    // The same mapping as normal C# code, for a Book that is already in memory
    // (e.g. right after creating it). Compile() turns the expression into a Func; done once.
    private static readonly Func<Book, BookResponse> CompiledProjection = Projection.Compile();

    public static BookResponse FromEntity(Book book) => CompiledProjection(book);
}

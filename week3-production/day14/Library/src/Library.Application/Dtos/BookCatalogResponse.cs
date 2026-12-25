using Library.Application.Abstractions;

namespace Library.Application.Dtos;

// Day 14 Step 3: GET /api/books/3/catalog → our book + what Open Library knows about it.
public record BookCatalogResponse(int BookId, string Title, string Author, CatalogEntry Catalog);

using Library.Application.Dtos;

namespace Library.Application.Services;

// The possible outcomes of IBookCatalogService.GetAsync; the controller maps each to a status code.
// Day 15: moved here, like LoanResults.cs and MemberResults.cs (small result types grouped per service).
public enum BookCatalogStatus { Found, BookNotFound, NotInCatalog, CatalogUnavailable }

public record BookCatalogResult(BookCatalogStatus Status, BookCatalogResponse? Response = null);

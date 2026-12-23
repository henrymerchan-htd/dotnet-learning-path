using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Library.Application.Abstractions;

// Day 11: the CONTRACT for the database, written by Application, implemented by Infrastructure
// (LibraryDbContext : DbContext, ILibraryDbContext).
//
// Application says WHAT it needs (these tables, save, transactions). It never sees the real
// LibraryDbContext, SQL Server, the connection string, configurations or migrations.
//
// Trade-off (the "Jason Taylor" Clean Architecture template does the same): Application
// references the EF Core package (DbSet, LINQ to SQL, ExecuteUpdateAsync) but NOT a database
// provider. The pure alternative is a repository method for every query (more code).
public interface ILibraryDbContext
{
    DbSet<Book> Books { get; }
    DbSet<Member> Members { get; }
    DbSet<Loan> Loans { get; }
    DbSet<Genre> Genres { get; }

    // Transactions (LoanService.BorrowAsync).
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

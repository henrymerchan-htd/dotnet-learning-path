using Library.Application.Abstractions;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library.Infrastructure.Data;

// The DbContext is EF Core's "session" with the database:
// - it knows which tables exist (one DbSet per table),
// - it tracks the objects you load and change,
// - SaveChanges() writes all tracked changes in one transaction.
// Day 11: it also IMPLEMENTS ILibraryDbContext (the contract Application wrote). It already
// has Books, Members, Loans, Genres, Database and SaveChangesAsync, so nothing else is needed.
public class LibraryDbContext : DbContext, ILibraryDbContext
{
    // EF Core passes the settings (which database, which connection string) in here.
    // Day 11: configured in AddInfrastructure() (DependencyInjection.cs).
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options)
        : base(options)
    {
    }

    // One DbSet per table. "Books" becomes the table name; each Book object is one row.
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<Genre> Genres => Set<Genre>();
    // No DbSet for the BookGenres join table: EF manages it through Book.Genres / Genre.Books.

    // Called once, when EF builds its model of the database. Our chance to override conventions.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Finds every IEntityTypeConfiguration<T> class in this project (e.g. BookConfiguration)
        // and applies it, so this method doesn't grow with every new entity.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LibraryDbContext).Assembly);
    }
}

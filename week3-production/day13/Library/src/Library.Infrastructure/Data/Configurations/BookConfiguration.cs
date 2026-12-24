using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

// FLUENT API: how the Book class maps to the Books table.
// It overrides the conventions from Step 2 and keeps Book.cs a plain class (no EF attributes).
// LibraryDbContext.OnModelCreating finds this class automatically (ApplyConfigurationsFromAssembly).
public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        // Table name (the convention already gives "Books"; being explicit documents it).
        builder.ToTable("Books", table =>
        {
            // CHECK constraint: the database itself rejects impossible years.
            table.HasCheckConstraint("CK_Books_Year", "[Year] BETWEEN 1450 AND 2100");
        });

        // Primary key (the convention already picks "Id").
        builder.HasKey(book => book.Id);

        // nvarchar(max) → nvarchar(200) NOT NULL
        builder.Property(book => book.Title)
            .IsRequired()
            .HasMaxLength(200);

        // nvarchar(max) → nvarchar(150) NOT NULL
        builder.Property(book => book.Author)
            .IsRequired()
            .HasMaxLength(150);

        // Index: speeds up "find books by author" (WHERE Author = ...).
        // Possible now because nvarchar(max) columns can't be indexed, nvarchar(150) can.
        builder.HasIndex(book => book.Author);

        // SEED DATA (Step 8): inserted by a migration, not by Program.cs.
        // Rules: explicit Ids, constant values, and no navigation properties
        // (relationships are seeded with the foreign key values instead).
        builder.HasData(
            new Book { Id = 1, Title = "Clean Code", Author = "Robert C. Martin", Year = 2008 },
            new Book { Id = 2, Title = "The Pragmatic Programmer", Author = "Andrew Hunt, David Thomas", Year = 1999 },
            new Book { Id = 3, Title = "Domain-Driven Design", Author = "Eric Evans", Year = 2003, IsAvailable = false },
            new Book { Id = 4, Title = "Refactoring", Author = "Martin Fowler", Year = 1999 });
    }
}

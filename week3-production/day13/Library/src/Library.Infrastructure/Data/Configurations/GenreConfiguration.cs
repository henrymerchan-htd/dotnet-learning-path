using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

// Genre ↔ Book is MANY-TO-MANY:
//   Book >──< Genre   stored as   Books ──< BookGenres >── Genres
// There's no BookGenre class in C#: EF creates and manages the join table for us.
public class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        builder.ToTable("Genres");

        builder.Property(genre => genre.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(genre => genre.Name)
            .IsUnique();

        // "a Genre HAS MANY Books, WITH MANY Genres". Both sides are collections.
        // UsingEntity names the join table (the default name would be "BookGenre")
        // and lets us configure it: here, to seed the book ↔ genre links.
        builder.HasMany(genre => genre.Books)
            .WithMany(book => book.Genres)
            .UsingEntity("BookGenres", joinTable =>
            {
                // There's no BookGenre class, so each row is an ANONYMOUS object whose
                // property names match the join table's columns (BooksId, GenresId).
                joinTable.HasData(
                    new { BooksId = 1, GenresId = 1 },   // Clean Code              → Software Craftsmanship
                    new { BooksId = 2, GenresId = 1 },   // The Pragmatic Programmer → Software Craftsmanship
                    new { BooksId = 3, GenresId = 2 },   // Domain-Driven Design     → Software Design
                    new { BooksId = 4, GenresId = 1 },   // Refactoring              → Software Craftsmanship
                    new { BooksId = 4, GenresId = 2 });  // Refactoring              → Software Design
            });

        builder.HasData(
            new Genre { Id = 1, Name = "Software Craftsmanship" },
            new Genre { Id = 2, Name = "Software Design" });
    }
}

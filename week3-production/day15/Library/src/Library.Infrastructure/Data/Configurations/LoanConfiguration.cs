using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

// Loan is the "many" side of two ONE-TO-MANY relationships:
//   Member (1) ──< Loan (many)      Book (1) ──< Loan (many)
// The relationships are configured here, on the side that owns the foreign keys.
public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans");

        // Read it as a sentence: "a Loan HAS ONE Member, WITH MANY Loans,
        // using the foreign key MemberId".
        builder.HasOne(loan => loan.Member)
            .WithMany(member => member.Loans)
            .HasForeignKey(loan => loan.MemberId)
            // Deleting a member deletes their loans too (ON DELETE CASCADE).
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(loan => loan.Book)
            .WithMany(book => book.Loans)
            .HasForeignKey(loan => loan.BookId)
            // A book with loan history can't be deleted (ON DELETE NO ACTION → SQL error).
            // We keep the history instead of silently deleting it.
            .OnDelete(DeleteBehavior.Restrict);

        // Day 9 Step 7: replaced the plain index on ReturnedAt (SQL Server didn't use it:
        // almost every loan is returned, so "ReturnedAt IS NULL" scanned the whole table anyway).
        //
        // FILTERED index: it only contains loans that are NOT returned (a small, shrinking set).
        // Sorted by DueAt, so "overdue" (DueAt < now) and "open" (DueAt >= now) are a quick SEEK.
        // INCLUDE: extra columns copied into the index, so the query doesn't go back to the table.
        // ReturnedAt MUST be included too: SQL Server re-checks "ReturnedAt IS NULL" and, if the
        // column isn't in the index, does a LOOKUP into the table for every row (and then
        // prefers a full scan instead). Found by reading the execution plan.
        builder.HasIndex(loan => loan.DueAt)
            .HasDatabaseName("IX_Loans_DueAt_NotReturned")
            .HasFilter("[ReturnedAt] IS NULL")
            .IncludeProperties(loan => new { loan.ReturnedAt, loan.LoanedAt, loan.BookId, loan.MemberId });

        // Relationships are seeded with FOREIGN KEY VALUES (BookId, MemberId),
        // never with navigation objects (Book = ..., Member = ...).
        builder.HasData(
            // Ana borrowed Clean Code and returned it (history).
            new Loan
            {
                Id = 1,
                BookId = 1,
                MemberId = 1,
                LoanedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
                DueAt = new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc),
                ReturnedAt = new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc)
            },
            // Luis has Domain-Driven Design right now (that's why book 3 has IsAvailable = false).
            new Loan
            {
                Id = 2,
                BookId = 3,
                MemberId = 2,
                LoanedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                DueAt = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
                ReturnedAt = null
            });
    }
}

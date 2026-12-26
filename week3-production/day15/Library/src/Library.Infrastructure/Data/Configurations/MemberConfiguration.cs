using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("Members");

        builder.Property(member => member.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(member => member.Email)
            .IsRequired()
            .HasMaxLength(200);

        // UNIQUE index: two members can't share an email (the database enforces it).
        builder.HasIndex(member => member.Email)
            .IsUnique();

        // Dates must be CONSTANT. DateTime.UtcNow would change on every build, so EF would
        // see a "model change" each time and want a new migration.
        builder.HasData(
            new Member { Id = 1, Name = "Ana Torres", Email = "ana@example.com", JoinedAt = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc) },
            new Member { Id = 2, Name = "Luis Gómez", Email = "luis@example.com", JoinedAt = new DateTime(2026, 3, 5, 0, 0, 0, DateTimeKind.Utc) });
    }
}

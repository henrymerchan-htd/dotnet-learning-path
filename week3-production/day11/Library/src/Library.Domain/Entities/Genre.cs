namespace Library.Domain.Entities;

// A category like "Software Design". Many-to-many with Book.
public class Genre : IEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    // The other side of Book.Genres.
    public List<Book> Books { get; set; } = [];
}

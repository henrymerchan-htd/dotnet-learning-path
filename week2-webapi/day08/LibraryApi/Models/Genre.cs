namespace LibraryApi.Models;

// A category like "Software Design". Many-to-many with Book.
public class Genre : IEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;   // unique (see GenreConfiguration)

    // The other side of Book.Genres. No join class needed: EF creates the join table.
    public List<Book> Books { get; set; } = [];
}

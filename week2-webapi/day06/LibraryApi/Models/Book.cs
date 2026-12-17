namespace LibraryApi.Models;

public class Book : IEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public int Year { get; set; }

    public bool IsAvailable { get; set; } = true;
}

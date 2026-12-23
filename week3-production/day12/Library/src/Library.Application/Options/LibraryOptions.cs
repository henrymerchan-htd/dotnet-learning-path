namespace Library.Application.Options;

public class LibraryOptions
{
    public const string SectionName = "Library";

    public string Name { get; set; } = string.Empty;

    public int DefaultPageSize { get; set; } = 10;

    public int MaxPageSize { get; set; } = 50;

    public int LoanDays { get; set; } = 14;   // how long a member can keep a book

    public string CoversApiKey { get; set; } = string.Empty;
}

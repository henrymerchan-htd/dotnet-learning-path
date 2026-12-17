namespace LibraryApi.Options;

public class LibraryOptions
{
    public const string SectionName = "Library";

    public string Name { get; set; } = string.Empty;

    public int DefaultPageSize { get; set; } = 10;

    public int MaxPageSize { get; set; } = 50;

    public string CoversApiKey { get; set; } = string.Empty;
}

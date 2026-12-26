namespace Library.Infrastructure.Catalog;

// Day 14 Step 3: settings for the Open Library client ("BookCatalog" in appsettings).
public class BookCatalogOptions
{
    public const string SectionName = "BookCatalog";

    public string BaseUrl { get; set; } = "https://openlibrary.org/";

    // Open Library asks every app to identify itself. A generic name: no personal data.
    public string UserAgent { get; set; } = "LibraryLearningApp/1.0";

    // How long ONE try may take, and how long ALL tries together (retries included) may take.
    public int AttemptTimeoutSeconds { get; set; } = 3;
    public int TotalTimeoutSeconds { get; set; } = 10;
    public int MaxRetryAttempts { get; set; } = 2;
}

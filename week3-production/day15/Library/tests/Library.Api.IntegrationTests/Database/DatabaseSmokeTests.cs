using System.Net;
using System.Net.Http.Json;
using Library.Application.Common;
using Library.Application.Dtos;
using Microsoft.Data.SqlClient;

namespace Library.Api.IntegrationTests.Database;

// Day 12 Step 6: "is the real database there, and did our migrations build it right?"
// These only READ the seed data, so they are safe to run in any order.
[Collection(DatabaseCollection.Name)]
public class DatabaseSmokeTests(SqlServerApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();   // anonymous on purpose: reads are public (Day 13)
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Migrations_CreatedTheTablesAndTheSeedData()
    {
        // Talk to SQL Server directly (no API) to see what the migrations built.
        await using var connection = new SqlConnection(factory.ConnectionString);
        await connection.OpenAsync(_ct);
        await using var command = new SqlCommand(
            "SELECT (SELECT COUNT(*) FROM __EFMigrationsHistory), (SELECT COUNT(*) FROM Books), (SELECT COUNT(*) FROM Members)",
            connection);
        await using var reader = await command.ExecuteReaderAsync(_ct);
        await reader.ReadAsync(_ct);

        Assert.Equal(6, reader.GetInt32(0));   // our 6 migrations (Day 14: + AddLoanOverdueNoticeSentAt)
        Assert.True(reader.GetInt32(1) >= 4);  // ≥: other tests may ADD books, never remove the seed
        Assert.True(reader.GetInt32(2) >= 2);
    }

    [Fact]
    public async Task GetBookById_ReadsASeedBookFromSqlServer()
    {
        // The FULL path: HTTP → controller → BookService → EfRepository → SQL Server → JSON.
        BookResponse? book = await _client.GetFromJsonAsync<BookResponse>("/api/books/1", _ct);

        Assert.Equal(new BookResponse(1, "Clean Code", "Robert C. Martin", 2008, true), book);
    }

    [Fact]
    public async Task GetBooks_ReturnsAPageFromSqlServer()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<BookResponse>>("/api/books?page=1&pageSize=2", _ct);

        Assert.NotNull(page);
        Assert.Equal(2, page.Items.Count);   // OFFSET/FETCH ran in SQL
        Assert.True(page.TotalCount >= 4);
    }

    [Fact]
    public async Task MostBorrowedReport_RunsTheRawSql()
    {
        // ReportQueries: Database.SqlQuery<T> with a CTE and RANK() OVER (Day 9). Only a REAL
        // SQL Server can run it: InMemory can't, and a fake would test nothing.
        HttpResponseMessage response = await _client.GetAsync("/api/reports/most-borrowed?top=5", _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = await response.Content.ReadFromJsonAsync<List<MostBorrowedBookRow>>(_ct);
        Assert.NotEmpty(rows!);
    }
}

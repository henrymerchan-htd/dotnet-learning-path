# Day 12 overview: testing

Solution: [`week3-production/day12/Library`](../week3-production/day12/Library). It is the Day 11 solution ([overview](day11-overview.md)) with the `src/` code **unchanged**, plus two test projects: **75 tests**, 0 warnings, about 12–25 s for everything (most of it is starting SQL Server).

```bash
cd week3-production/day12/Library
dotnet test                                              # everything (Docker must be running)
dotnet test --project tests/Library.Application.UnitTests   # unit tests only (no Docker)
```

## 1. The big picture: three kinds of tests

```
          ▲  fewer, slower, more realistic
         ╱ ╲
        ╱E2E╲          the deployed app from outside (not built yet → Day 14)
       ╱─────╲
      ╱ INTEG-╲        HTTP → controller → service → REAL SQL Server   (38 tests)
     ╱ RATION  ╲
    ╱───────────╲
   ╱    UNIT     ╲     pure C# + services with fake dependencies       (37 tests)
  ╱───────────────╲
 ▼  many, fast (ms), cheap
```

| | Unit | Integration | E2E |
| --- | --- | --- | --- |
| Who calls the code | the **test** calls the class directly | the test sends **HTTP**; the **app** calls the controller and the service | the test sends HTTP to a **running** app (another process or server) |
| Dependencies | fakes (NSubstitute) | real by default; can swap one with `ConfigureTestServices` | nothing can be swapped |
| Database | none | a real SQL Server in Docker (Testcontainers) | the app's own |

## 2. The solution

```
day12/Library/
├── Library.slnx                                (+ a "tests" folder)
├── src/                                        Day 11, unchanged
└── tests/
    ├── Library.Application.UnitTests/          → references Library.Application
    │   ├── Common/PagedResultTests.cs
    │   ├── Dtos/CreateBookRequestTests.cs
    │   ├── Dtos/CreateMemberRequestTests.cs
    │   ├── Dtos/LoanSearchParametersTests.cs
    │   ├── Dtos/RecordValidationPitfallTests.cs
    │   └── Services/BookServiceTests.cs
    └── Library.Api.IntegrationTests/           → references Library.Api
        ├── LibraryApiFactory.cs                the API in memory, NO database
        ├── ValidationAndErrorTests.cs
        ├── BooksControllerWithFakeServiceTests.cs
        └── Database/
            ├── SqlServerApiFactory.cs          the API in memory + a REAL SQL Server container
            ├── DatabaseCollection.cs           "share ONE container between these classes"
            ├── ApiClientExtensions.cs          helpers: CreateBookAsync, BorrowAsync, ReadAsync<T>
            ├── DatabaseSmokeTests.cs
            ├── BooksDatabaseTests.cs
            ├── LoansDatabaseTests.cs
            └── MembersDatabaseTests.cs
```

Packages:

| Project | Packages |
| --- | --- |
| both | `xunit.v3` 4.0.4, `xunit.runner.visualstudio` 4.0.2, `Microsoft.NET.Test.Sdk` 18.13.0, `NSubstitute` 6.2.0 |
| integration | `Microsoft.AspNetCore.Mvc.Testing` 10.0.16, `Testcontainers.MsSql` 4.17.0, `Microsoft.Extensions.TimeProvider.Testing` 10.11.1 |

The root `global.json` has `"test": { "runner": "Microsoft.Testing.Platform" }`: xUnit v3 uses Microsoft's new test runner, and on the .NET 10 SDK `dotnet test` only runs it after this opt-in.

## 3. What each file tests

| File | Tests | What it proves |
| --- | --- | --- |
| `CreateBookRequestTests` | 1 | `ToEntity` trims and sets `IsAvailable = true`; the Id stays 0 |
| `PagedResultTests` | 6 | `TotalPages` rounds up (Theory) |
| `LoanSearchParametersTests` | 11 | `Page ≥ 1` (edge values), `from ≤ to` (`TheoryData` with dates) |
| `CreateMemberRequestTests` | 5 | the email is trimmed and lower-case; `ToEntity` |
| `RecordValidationPitfallTests` | 1 | a **learning test**: the plain `Validator` ignores rules on record parameters |
| `BookServiceTests` | 13 | the 4 delete outcomes, update (`IsAvailable` never changes), create, paging limits (fakes) |
| `ValidationAndErrorTests` | 13 | the record validation through HTTP (400 + `errors.X`), 404, 405, ProblemDetails |
| `BooksControllerWithFakeServiceTests` | 7 | the controller turns each service result into the right status code and body |
| `DatabaseSmokeTests` | 4 | 5 migrations applied, seed data, paging in SQL, the raw SQL report |
| `BooksDatabaseTests` | 5 | create → read back (201 + Location), update, delete, 409 for books with loans |
| `LoansDatabaseTests` | 7 | borrow → 409 → return → borrow; **10 parallel borrows → exactly 1 wins**; renew; **overdue with a fake clock**; loan search |
| `MembersDatabaseTests` | 2 | duplicate email → 409; **20 parallel creates → 1 × 201, 19 × 409, never a 500** |

**Proof that the tests are useful:** breaking a rule on purpose made them fail. Removing the on-loan check failed `DeleteAsync_BookIsOnLoan`. Removing `&& b.IsAvailable` from the borrow `UPDATE` failed the lifecycle test and the race test ("Expected: 1, Actual: 10").

## 4. The ideas, one line each

| Idea | Remember |
| --- | --- |
| **Test project** | A separate project in `tests/`. The app never ships with test code. |
| **`[Fact]`** | One test. Name it `Method_Situation_Result`. |
| **`[Theory]` + `[InlineData]`** | One test, many rows of constant values. Each row is its own result. |
| **`[MemberData]` + `TheoryData<...>`** | Rows that can't be constants (dates, long strings). Typed. |
| **Arrange–Act–Assert** | Prepare → do ONE thing → check. |
| **`Assert.Equal(expected, actual)`** | Expected comes **first**. |
| **Fresh instance per test** | xUnit creates the class again for every test: the constructor is `beforeEach`. |
| **Edge values** | Test on the limit and one step outside it (1449, 1450, 2100, 2101). |
| **Stub vs mock** | Stub = `.Returns(x)` (what the fake answers). Mock = `.Received()` / `.DidNotReceive()` (how it was called). |
| **Don't fake EF Core** | A fake `DbSet` fails (`IAsyncQueryProvider`). InMemory has no transactions, no `ExecuteUpdate`, no constraints. |
| **`WebApplicationFactory<Program>`** | The real `Program.cs` in memory + an `HttpClient`. (.NET 10: `Program` is already public.) |
| **`UseEnvironment("Testing")`** | No User Secrets → tests can never touch your dev database. |
| **`ConfigureTestServices`** | Runs after `Program.cs`, so the last registration wins: swap one service for a fake. |
| **`IClassFixture` / `ICollectionFixture`** | Share an expensive thing on purpose: per class (the app) / per group of classes (SQL Server). |
| **Testcontainers** | A real, new, empty SQL Server per run; random port and password; deleted at the end (Ryuk cleans up after a crash). |
| **Shared database rules** | Each test creates its own data (unique titles and emails), only reads the seed, uses `>=` for counts. |
| **`FakeTimeProvider`** | Time travel: `clock.Advance(15 days)`. It's why we injected `TimeProvider` on Day 9. |
| **`TestContext.Current.CancellationToken`** | Pass it everywhere (analyzer `xUnit1051`) so a stopped run stops quickly. |
| **Functional core, imperative shell** | Move pure rules into the domain (`loan.Renew(...)`) so more code can be unit tested. |

## 5. Quick reference

```csharp
// Unit: real service, fake dependencies
var repo = Substitute.For<IRepository<Book>>();
repo.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(new Book { Id = 3, IsAvailable = false });
var result = await new BookService(repo, loans, Options.Create(new LibraryOptions()), NullLogger<BookService>.Instance)
    .DeleteAsync(3, ct);
Assert.Equal(DeleteBookResult.OnLoan, result);
await repo.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());

// Integration: the API in memory
public class LibraryApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder b) => b.UseEnvironment("Testing");
}
var response = await factory.CreateClient().PostAsJsonAsync("/api/books", new { title = "", year = 3000 }, ct);
Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

// Swap one service
factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddScoped(_ => fakeService))).CreateClient();

// Real SQL Server
MsSqlContainer sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
await sql.StartAsync();
builder.UseSetting("ConnectionStrings:Library", sql.GetConnectionString());
await db.Database.MigrateAsync();
```

### NestJS → .NET (new today)

| NestJS / Jest | .NET / xUnit |
| --- | --- |
| `describe` / `it` | test class / `[Fact]` |
| `it.each([...])` | `[Theory]` + `[InlineData]` / `[MemberData]` |
| `expect(a).toBe(b)` | `Assert.Equal(b, a)` |
| `beforeEach` / `afterEach` | constructor / `Dispose` |
| `beforeAll` / `afterAll` | `IClassFixture<T>` / `ICollectionFixture<T>` (+ `IAsyncLifetime`) |
| `jest.fn()`, `mockResolvedValue`, `toHaveBeenCalledWith` | `Substitute.For<T>()`, `.Returns()`, `.Received()` |
| `jest.useFakeTimers()` | `FakeTimeProvider` |
| `Test.createTestingModule` + Supertest | `WebApplicationFactory<Program>` + `CreateClient()` |
| `.overrideProvider(X).useValue(mock)` | `ConfigureTestServices(s => s.AddScoped(_ => mock))` |
| `@testcontainers/postgresql` | `Testcontainers.MsSql` |
| `test/app.e2e-spec.ts` (in memory) | ⚠️ that's really integration = `WebApplicationFactory` |
| Playwright | Playwright for .NET |

## 6. Questions to ask the team

1. xUnit, NUnit or MSTest? xUnit v2 or v3? VSTest or Microsoft.Testing.Platform?
2. Moq or NSubstitute? Which assertion library (FluentAssertions needs a licence since v8)?
3. Do integration tests use Testcontainers, a shared test database, or (hopefully not) EF InMemory?
4. How is test data reset: unique data per test, Respawn, or a new database per run?
5. Do the tests run in CI on every pull request? Is Docker available there?
6. Are there E2E tests (Playwright, Postman/Newman)? Against which environment?

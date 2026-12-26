# Days: goals, exercises and reference solutions

For each day: the **goal**, the **exercise steps** to give one at a time (`/tutor next`), the **reference** folder to compare with (`/tutor check`, `/tutor solution`), and the **key ideas** to make sure the learner understood. Full topic lists are in `docs/learning-plan.md`; Days 8–15 also have `docs/dayNN-overview.md`.

The learner works in `practice/dayNN/` (git-ignored). Days 6+ build one evolving **Library API**: they can copy their own previous day, or the reference of the previous day, as a starting point.

---

## Week 1: the C# language (console apps)

### Day 1: tooling and the basics
- **Goal:** create, build and run console apps; basic types, strings, control flow, lists.
- **Exercise:** 1) `dotnet new console -o practice/day01/TipCalculator` and run it. 2) Read the bill and tip % with `Console.ReadLine()`, parse with `decimal.TryParse` (re-ask on bad input). 3) Print the tip and the total with `$"{value:C}"`. 4) Add a `switch` expression for a "service rating" → tip %.
- **Reference:** `week1-csharp/day01/` (`tip-calculator`, `types-and-strings`, `branches-loops`, `pattern-matching`, `list`, `numbers`, `tuples-and-types`, `calculator-exercise`)
- **Key ideas:** `.csproj` + top-level `Program.cs`; `decimal` for money (not `double`); `TryParse` instead of exceptions; `$"..."` and raw strings `"""`; `var` is still static typing.

### Day 2: classes, records, structs
- **Goal:** model data the C# way.
- **Exercise:** 1) Model `Book`, `Member`, `Loan` for a library. 2) Choose `class` vs `record` for each and justify it. 3) Use `init`, a primary constructor, and a `with` expression. 4) Show value equality (`record ==`) vs reference equality (`class ==`).
- **Reference:** `week1-csharp/day02/` (`library-domain`, `classes`, `methods`, `types-in-depth`)
- **Key ideas:** value vs reference types (`struct` vs `class`); records = value equality + `with`; `const` vs `readonly`; access modifiers incl. `internal`.

### Day 3: interfaces, inheritance, generics, nullability
- **Goal:** abstractions and null safety.
- **Exercise:** 1) Write `IRepository<T>` (`GetById`, `GetAll`, `Add`, `Remove`). 2) Implement `InMemoryRepository<T>` with a constraint (`where T : IEntity`). 3) Turn on nullable warnings and fix every one (`?`, `??`, `?.`, no `!` unless justified). 4) Add a `switch` expression with property/list patterns.
- **Reference:** `week1-csharp/day03/` (`library-repository`, `generics-and-nullability`, `inheritance-and-interfaces`, `patterns-advanced`)
- **Key ideas:** interfaces exist at runtime (unlike TS); generic constraints; nullable reference types ≈ `strictNullChecks`; composition over inheritance; `sealed`.

### Day 4: collections and LINQ
- **Goal:** query in-memory data fluently.
- **Exercise:** 1) Seed a list of loans. 2) Solve LINQ katas: overdue loans, top 3 borrowers, loans per month, average loan length, members with no loans. 3) Show deferred execution (change the list after building the query). 4) Write one extension method.
- **Reference:** `week1-csharp/day04/` (`linq-katas`, `collections`, `delegates-events-extensions`)
- **Key ideas:** `IEnumerable<T>` is lazy; `ToList()` materializes; `First` vs `FirstOrDefault` vs `Single`; `GroupBy`; `Func<T>`/`Action<T>`; events ≈ EventEmitter.

### Day 5: async, exceptions, review
- **Goal:** async/await done right.
- **Exercise:** 1) Call 3 public HTTP endpoints **in parallel** with `HttpClient` + `Task.WhenAll`. 2) Deserialize to records with `System.Text.Json`. 3) Add a `CancellationToken` with a timeout. 4) Handle failures with `try/catch` and a custom exception; use `using`/`await using`.
- **Reference:** `week1-csharp/day05/async-programming`
- **Key ideas:** `Task` ≈ Promise, `WhenAll` ≈ `Promise.all`; **never `.Result` / `.Wait()` / `async void`**; cancellation is explicit (pass the token); `IDisposable`.

---

## Week 2: Web API + EF Core + SQL Server

### Day 6: first Web API
- **Goal:** the same CRUD API in both styles.
- **Exercise:** 1) `dotnet new webapi --use-controllers`. 2) `BooksController` with GET all / GET by id / POST / PUT / DELETE over an in-memory list. 3) Correct status codes (`201 CreatedAtAction`, `404`, `204`). 4) Rebuild it as a Minimal API. 5) A `.http` file with every request.
- **Reference:** `week2-webapi/day06/LibraryApi` (controllers), `week2-webapi/day06/MinimalApi`
- **Key ideas:** `[ApiController]` + attribute routing ≈ `@Controller`/`@Get`; `ActionResult<T>`; Minimal APIs ≈ Express-style handlers; Swagger/OpenAPI; launch settings/ports.

### Day 7: dependency injection and configuration
- **Goal:** services, lifetimes and typed config.
- **Exercise:** 1) Move logic into `IBookService`/`BookService`. 2) Register it (`AddScoped`) and inject it. 3) Bind `"Library"` settings to `LibraryOptions` with `IOptions<T>` (page size). 4) Keep a secret in User Secrets.
- **Reference:** `week2-webapi/day07/LibraryApi`
- **Key ideas:** Transient / Scoped / Singleton (≈ NestJS scopes); **never inject Scoped into Singleton**; options pattern; config sources order (appsettings → env → User Secrets in Development).

### Day 8: EF Core with SQL Server
- **Goal:** a real database.
- **Exercise:** 1) Start SQL Server (`docker compose up -d` at the repo root). 2) `LibraryDbContext` + entities + Fluent API configuration. 3) First migration and `dotnet ef database update`. 4) Seed data with `HasData`. 5) Replace the in-memory repository with an async EF repository.
- **Reference:** `week2-webapi/day08/LibraryApi` · overview `docs/day08-overview.md`
- **Key ideas:** DbContext = unit of work + change tracker (Scoped); migrations ≈ TypeORM migrations; Fluent API instead of decorators; connection string in User Secrets; async EF methods.

### Day 9: querying well
- **Goal:** efficient queries.
- **Exercise:** 1) `GET /api/members/{id}/loans` with paging and filters. 2) Project to DTOs with `Select` (no entities in responses). 3) Log the generated SQL and read it. 4) Fix an N+1 problem; compare `Include` vs projection. 5) An index for the "overdue" query.
- **Reference:** `week2-webapi/day09/LibraryApi` · `docs/day09-overview.md`
- **Key ideas:** `IQueryable` builds SQL, `ToListAsync` runs it; `AsNoTracking`; projections; `TimeProvider` for "now"; atomic `ExecuteUpdateAsync` for races.

### Day 10: validation and error handling
- **Goal:** every bad request → a clear 4xx in one format.
- **Exercise:** 1) Request DTOs with data annotations. 2) `IValidatableObject` for a two-field rule. 3) ProblemDetails for every error. 4) `IExceptionHandler` for database conflicts (409) and the catch-all (500). 5) Update the `.http` expectations.
- **Reference:** `week2-webapi/day10/LibraryApi` · `docs/day10-overview.md`
- **Key ideas:** `[ApiController]` validates automatically (≈ `ValidationPipe`); validation (400) vs business rules (404/409); `int` + `[Required]` does nothing; ProblemDetails (RFC 9457).

---

## Week 3: production

### Day 11: solution structure (Clean Architecture)
- **Goal:** split the API into 4 projects with the same behaviour.
- **Exercise:** 1) Create `Library.Domain`, `Library.Application`, `Library.Infrastructure`, `Library.Api` + a `.slnx`. 2) Add references pointing **inward**. 3) Move the files. 4) `ILibraryDbContext` in Application, implemented in Infrastructure. 5) `AddApplication()` / `AddInfrastructure()`. 6) Migrations with `--project` + `--startup-project`.
- **Reference:** `week3-production/day11/Library` · `docs/day11-overview.md`
- **Key ideas:** dependency inversion; the compiler enforces layers (a missing `ProjectReference` = a locked door); composition root; `AddScoped<I>(sp => sp.GetRequiredService<T>())`.

### Day 12: testing
- **Goal:** unit + integration tests.
- **Exercise:** 1) An xUnit v3 unit test project: `[Fact]`, `[Theory]`. 2) Test `BookService` with NSubstitute fakes. 3) `WebApplicationFactory<Program>` integration tests. 4) Testcontainers SQL Server; a race test (10 parallel borrows → 1 wins). 5) `FakeTimeProvider` for "overdue".
- **Reference:** `week3-production/day12/Library/tests` · `docs/day12-overview.md`
- **Key ideas:** a new test class instance per test (≈ `beforeEach`); fixtures (`IClassFixture`, `ICollectionFixture`); don't fake EF; `ConfigureTestServices`; prove tests by breaking the code on purpose.

### Day 13: authentication and security
- **Goal:** JWT auth, policies, CORS, rate limiting.
- **Exercise:** 1) `AddAuthentication().AddJwtBearer()` + `dotnet user-jwts`. 2) Reads public, writes for librarians (`[Authorize(Policy)]`). 3) Secure by default: `MapControllers().RequireAuthorization()`. 4) A resource-based rule: a member may only borrow for themselves. 5) CORS + a per-user rate limiter (429). 6) Tests with self-signed test tokens.
- **Reference:** `week3-production/day13/Library` (+ `bruno/`) · `docs/day13-overview.md`
- **Key ideas:** 401 vs 403; claims (`iss`, `aud`, `sub`, roles); requirement + handler; `IAuthorizationService` + `Forbid()`; CORS is browser-only; middleware order.

### Day 14: capstone (background work and delivery)
- **Goal:** make the API production-ready.
- **Exercise:** 1) A `BackgroundService` sending one overdue reminder per loan (idempotent). 2) A typed `HttpClient` to Open Library with `AddStandardResilienceHandler`. 3) `HybridCache` with invalidation on writes. 4) `/health/live` and `/health/ready`. 5) A multi-stage `Dockerfile`. 6) `docker compose`: SQL → migration bundle → API.
- **Reference:** `week3-production/day14/Library` · `docs/day14-overview.md`
- **Key ideas:** scope per job run; never let `ExecuteAsync` throw; retry only safe calls; remove cache entries after the commit; liveness vs readiness; `localhost` inside a container; `.env` for secrets.

### Day 15: polish and prepare for the project
- **Goal:** review your own code and get ready for a real repo.
- **Exercise:** 1) Scan your capstone for naming issues (`_camelCase`, `Async`, `I` prefix). 2) Add `.editorconfig` + `Directory.Build.props` (analyzers, warnings as errors in CI); fix or justify every warning. 3) Run `dotnet format`. 4) Find any `.Result`/`.Wait()`/sync EF calls. 5) Read an unknown repo with the 12-point checklist. 6) Fill in `docs/first-week-questions.md` for your project.
- **Reference:** `week3-production/day15/Library` · `docs/day15-overview.md` · `docs/first-week-questions.md`
- **Key ideas:** C# naming vs TypeScript; tools enforce style, not reviewers; thread pool starvation; `global.json`, `Directory.*.props`, Central Package Management.

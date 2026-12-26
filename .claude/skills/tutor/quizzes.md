# Quizzes (5 per day)

Ask **one question at a time** and wait. The **A:** lines are model answers for you, not for the learner: accept any answer that shows the same understanding, and explain what's missing in 1–3 lines. End with a score and the topics to revisit.

## Day 1: tooling and basics
1. What is in a `.csproj`, and what's the NestJS equivalent? — **A:** the project file: target framework, package references, build settings. ≈ `package.json` + `tsconfig.json`.
2. Why `decimal` for money and not `double`? — **A:** `double` is binary floating point (0.1 + 0.2 ≠ 0.3); `decimal` is base-10 and exact for money.
3. `int.Parse` vs `int.TryParse`? — **A:** `Parse` throws on bad input; `TryParse` returns `false` and gives the value through `out`. Use `TryParse` for user input.
4. Is `var x = 5;` dynamic typing? — **A:** no. The type is inferred at compile time (`int`) and can't change.
5. What does `dotnet watch` do? — **A:** rebuilds and restarts (or hot-reloads) on file changes ≈ `nest start --watch` / nodemon.

## Day 2: classes, records, structs
1. Value type vs reference type, with one example of each? — **A:** a value type holds its data (copied on assignment: `int`, `struct`); a reference type holds a reference (`class`, `string`, arrays). Copying a class variable shares the same object.
2. Two records with the same values: `==`? Two classes? — **A:** records: `true` (value equality). Classes: `false` unless it's the same instance.
3. What does `with` do? — **A:** creates a copy of a record with some properties changed (≈ `{ ...obj, x: 1 }`).
4. `const` vs `readonly`? — **A:** `const` is a compile-time constant (primitives/strings); `readonly` is set once at runtime (in the constructor) and can be any type.
5. What does `internal` mean? — **A:** visible only inside the same project (assembly). TS has no direct equivalent.

## Day 3: interfaces, generics, nullability
1. Why can C# inject by interface but NestJS needs a token? — **A:** C# interfaces exist at runtime; TypeScript erases them at compile time.
2. What does `where T : IEntity` do? — **A:** a generic constraint: `T` must implement `IEntity`, so the code can use `T.Id`.
3. `string` vs `string?` with nullable reference types on? — **A:** `string` should never be null (the compiler warns); `string?` may be null and must be checked before use.
4. What do `?.`, `??` and `!` do? — **A:** `?.` = null-safe access; `??` = fallback if null; `!` = "trust me, it's not null" (silences the warning; use rarely).
5. Abstract class vs interface? — **A:** an abstract class can have state and shared code, and a class can inherit only one; a class can implement many interfaces. Prefer interfaces + composition.

## Day 4: collections and LINQ
1. What is deferred execution? — **A:** a LINQ query on `IEnumerable` doesn't run until it's enumerated (`foreach`, `ToList()`, `Count()`). Changing the source before that changes the result.
2. `First`, `FirstOrDefault`, `Single`: differences? — **A:** `First` throws if empty; `FirstOrDefault` returns `null`/default; `Single` throws if there isn't exactly one.
3. `IEnumerable<T>` vs `IReadOnlyList<T>` as a return type? — **A:** `IEnumerable` may be lazy and re-run on every enumeration; `IReadOnlyList` is materialized, with `Count` and an index.
4. Write a LINQ query: the top 3 members by number of loans. — **A:** `loans.GroupBy(l => l.MemberId).OrderByDescending(g => g.Count()).Take(3).Select(g => new { g.Key, Count = g.Count() })`.
5. What is an extension method? — **A:** a static method with `this T` as its first parameter, called like an instance method (`services.AddApplication()`).

## Day 5: async and exceptions
1. Run 3 HTTP calls in parallel and wait for all of them. — **A:** start the three tasks, then `await Task.WhenAll(t1, t2, t3)` (≈ `Promise.all`).
2. Why avoid `.Result` and `.Wait()`? — **A:** they block a thread while waiting; under load this starves the thread pool (and can deadlock in some contexts). Use `await`.
3. Why avoid `async void`? — **A:** its exceptions can't be caught by the caller and can crash the process; it can't be awaited. Use `async Task`.
4. What is a `CancellationToken` for? — **A:** cooperative cancellation: pass it down so work stops when the client disconnects or a timeout fires.
5. What does `using var stream = ...;` guarantee? — **A:** `Dispose()` is called at the end of the scope, even if an exception is thrown (≈ `try/finally`).

## Day 6: first Web API
1. What does `[ApiController]` add? — **A:** automatic 400 on invalid models, binding inference (`[FromBody]`…), ProblemDetails for errors.
2. Which status code and helper for a successful POST that creates a book? — **A:** 201 with `CreatedAtAction(nameof(GetById), new { id }, book)`, which also sets the `Location` header.
3. Controllers vs Minimal APIs? — **A:** controllers = classes with attributes (≈ NestJS controllers); Minimal APIs = handlers mapped in code (`app.MapGet`), ≈ Express. Same pipeline underneath.
4. `ActionResult<T>` vs returning `T`? — **A:** `ActionResult<T>` can return either the data (200) or another result (`NotFound()`), and still documents `T` in OpenAPI.
5. Where do the ports come from when you `dotnet run`? — **A:** `Properties/launchSettings.json` (Development), or `--urls` / `ASPNETCORE_URLS` / `ASPNETCORE_HTTP_PORTS`.

## Day 7: DI and configuration
1. Transient, Scoped, Singleton: when is each created? — **A:** Transient: every injection; Scoped: once per HTTP request; Singleton: once per app.
2. Why is injecting a Scoped service into a Singleton a bug? — **A:** the Singleton keeps the first Scoped instance forever (a "captive dependency"), e.g. one `DbContext` shared by all requests and threads. In Development, ASP.NET Core throws on startup.
3. How do you read the `"Library"` section as a typed object? — **A:** `builder.Services.Configure<LibraryOptions>(config.GetSection("Library"))`, then inject `IOptions<LibraryOptions>`.
4. Config sources, from lowest to highest priority? — **A:** `appsettings.json` → `appsettings.{Environment}.json` → User Secrets (Development) → environment variables → command line.
5. Where should an API key live in development, and why not in appsettings? — **A:** User Secrets (a file outside the repo); appsettings is committed to git.

## Day 8: EF Core
1. What is a `DbContext`, and what lifetime does it have? — **A:** a unit of work + change tracker + the gateway to the tables; Scoped (one per request); not thread-safe.
2. What does a migration contain, and how do you apply it? — **A:** C# code with `Up`/`Down` schema changes (+ a model snapshot); `dotnet ef database update`.
3. Fluent API vs data annotations? — **A:** both configure the model; the Fluent API (`IEntityTypeConfiguration<T>`) keeps entities clean and can do more (indexes, relationships, filters).
4. How do you seed related data with `HasData`? — **A:** with explicit primary keys and **foreign key values** (`BookId = 1`), never navigation objects.
5. Where does the connection string go? — **A:** User Secrets locally, environment variables / Key Vault in production; never in appsettings.

## Day 9: querying well
1. When does an `IQueryable` query hit the database? — **A:** when it's materialized: `ToListAsync`, `FirstOrDefaultAsync`, `CountAsync`, `foreach`.
2. What is the N+1 problem, and two ways to fix it? — **A:** 1 query for the list + 1 per row for related data. Fix: project with `Select` (one JOIN), or `Include`.
3. What does `AsNoTracking()` do, and when should you use it? — **A:** skips the change tracker: faster and less memory for read-only queries.
4. Why project to DTOs instead of returning entities? — **A:** only the needed columns, no cycles/over-posting, a stable API contract.
5. How do you make "borrow" safe when two requests come at the same time? — **A:** an atomic conditional update: `ExecuteUpdateAsync` with `WHERE IsAvailable = 1`, then check the affected rows (1 = got it, 0 = someone else did).

## Day 10: validation and errors
1. Why does `[Required]` on an `int` do nothing? — **A:** a missing `int` becomes `0`, which is a value. Use `[Range(1, int.MaxValue)]` or `int?` + `[Required]`.
2. Validation vs business rule: who handles each, with which status? — **A:** validation (well-formed request) → `[ApiController]` → 400; business rules (needs data: not found, already borrowed) → the service → 404/409.
3. What is ProblemDetails? — **A:** the RFC 9457 JSON error format: `type`, `title`, `status`, `detail`, `instance` (+ `traceId`).
4. How do you turn a unique-index violation into a 409? — **A:** an `IExceptionHandler` that checks for a `DbUpdateException` with SQL error 2601/2627 and writes a 409 ProblemDetails.
5. Where do record validation attributes go? — **A:** on the constructor **parameters** (`record R([Required] string Name)`), not `[property: ...]`.

## Day 11: Clean Architecture
1. Which direction do project references point, and why? — **A:** inward (Api → Application → Domain; Infrastructure → Application). Inner layers must not depend on databases or the web.
2. Where is `ILibraryDbContext` declared, and where is it implemented? — **A:** declared in Application, implemented by `LibraryDbContext` in Infrastructure (dependency inversion).
3. How does the compiler stop Domain from using EF Core? — **A:** `Library.Domain.csproj` has no reference to EF Core or Infrastructure, so `using Microsoft.EntityFrameworkCore` doesn't compile.
4. Why `AddScoped<ILibraryDbContext>(sp => sp.GetRequiredService<LibraryDbContext>())` and not `AddScoped<ILibraryDbContext, LibraryDbContext>()`? — **A:** the factory returns the **same** DbContext for the request; the other form creates a second, separate instance.
5. What do `--project` and `--startup-project` mean in `dotnet ef`? — **A:** `--project` = where the migrations live (Infrastructure); `--startup-project` = the app that provides configuration and DI (Api).

## Day 12: testing
1. What is the xUnit equivalent of `beforeEach`, and of `beforeAll`? — **A:** the constructor (a new instance per test); `IClassFixture<T>` / `ICollectionFixture<T>` (+ `IAsyncLifetime`).
2. Stub vs mock in NSubstitute terms? — **A:** stub = `.Returns(x)` (what the fake answers); mock = `.Received()` / `.DidNotReceive()` (how it was called).
3. Why not test EF code with a fake `DbSet` or EF InMemory? — **A:** a fake `DbSet` fails on async LINQ; InMemory has no transactions, no `ExecuteUpdate`, no constraints. Use a real database (Testcontainers).
4. What does `WebApplicationFactory<Program>` give you? — **A:** the real app (`Program.cs`) in memory + an `HttpClient`; `ConfigureTestServices` can swap one service for a fake.
5. How do you prove a test is useful? — **A:** break the code on purpose (a mutation) and watch the test fail.

## Day 13: auth and security
1. 401 vs 403? — **A:** 401 = not authenticated (no or bad token); 403 = authenticated but not allowed.
2. What do `iss`, `aud` and `exp` mean in a JWT? — **A:** who issued it, who it's for, when it expires. The API validates all three plus the signature.
3. How do you make every endpoint require login except the public ones? — **A:** `app.MapControllers().RequireAuthorization()` + `[AllowAnonymous]` on public actions.
4. When do you need resource-based authorization? — **A:** when the rule needs data from the request or the database (e.g. "only your own loans"): `IAuthorizationService.AuthorizeAsync(User, resource, policy)` → `Forbid()`.
5. Does CORS protect the API from curl or other servers? — **A:** no. CORS is enforced by **browsers** only; it controls which websites may call you from JavaScript.

## Day 14: capstone
1. Why does a `BackgroundService` use `IServiceScopeFactory` instead of injecting the `DbContext`? — **A:** a hosted service is a singleton with no request scope; it creates a scope per run to get a fresh, scoped DbContext.
2. What happens if an exception escapes `ExecuteAsync` (.NET 8+)? — **A:** by default the host stops: the whole API goes down. Catch, log, retry next run.
3. Why not `new HttpClient()` per call? — **A:** socket exhaustion and stale DNS; `IHttpClientFactory` reuses connections. Typed clients get a configured `HttpClient`.
4. `/health/live` vs `/health/ready`: what does each check? — **A:** live: no dependencies (restart me only if I'm frozen); ready: SQL etc. (stop sending traffic if a dependency is down).
5. Inside a container, what does `localhost` mean, and how does the API reach SQL in compose? — **A:** the container itself; use the compose **service name** (`Server=sqlserver,1433`), or `host.docker.internal` for the host.

## Day 15: polish
1. C# naming: methods, private fields, constants, interfaces? — **A:** `PascalCase` methods, `_camelCase` private fields, `PascalCase` constants, `I` prefix on interfaces (+ `Async` suffix).
2. What are `.editorconfig` and `Directory.Build.props` for? — **A:** style/naming/analyzer rules for IDE + build; shared MSBuild settings for every project under the folder.
3. Why might a warning fail the build in CI but not locally? — **A:** `TreatWarningsAsErrors` enabled only when `CI=true` (or `-warnaserror` in the pipeline).
4. What is thread pool starvation, and what causes it in web code? — **A:** all pool threads are blocked, so new requests wait; caused by sync-over-async (`.Result`, `.Wait()`, sync EF/IO calls).
5. First three files to open in an unknown .NET repo? — **A:** `README.md`, `global.json` (SDK), the solution file (projects), then `Directory.Build.props` / `Directory.Packages.props`.

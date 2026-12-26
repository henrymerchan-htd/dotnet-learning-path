# C# / .NET 10 Learning Plan — 3 Weeks

Dec 1, 2026 · Henry Merchan

## Overview

In 15 working days (about 50 hours) you go from zero C# to shipping a tested ASP.NET Core Web API on .NET 10 with EF Core and SQL Server. The plan leans on your NestJS/TypeScript experience: most backend concepts carry over, so the time goes to the C# language, the .NET runtime and the tooling.

**Target stack:** .NET 10 (LTS) · C# 14 · ASP.NET Core Web API (controllers + Minimal APIs) · EF Core 10 · SQL Server · xUnit.

**Schedule:** Mon–Fri, 3–4 h per day, 3 weeks. Week 1 = the language, Week 2 = the web stack and data, Week 3 = production patterns plus a capstone API.

**Each day follows the same shape:**

| Block | Time | What you do |
| --- | --- | --- |
| Warm-up | 15–20 min | Re-read yesterday's notes, redo one exercise from memory |
| Learn | 60–90 min | Docs / course for the day's topics |
| Build | 90–120 min | Code the day's exercise; type it, don't copy it |
| Notes | 15 min | Write "in Node I'd do X, in C# it's Y" for each new idea |

**Setup (do this before Day 1, about 1 h):**

1. Install the .NET 10 SDK and check it with `dotnet --version`.
2. Pick an IDE: JetBrains Rider (free for non-commercial use) or VS Code + the C# Dev Kit extension. Ask the team which one they use.
3. Run SQL Server locally in Docker (`mcr.microsoft.com/mssql/server`) and install Azure Data Studio or the VS Code SQL extension.
4. Create one Git repo, `dotnet-learning`, with a folder per day.
5. Install the EF Core CLI: `dotnet tool install --global dotnet-ef`.

## Node / NestJS → .NET cheat sheet

NestJS is the closest thing in the Node world to ASP.NET Core: modules, decorators, DI and controllers were borrowed from Angular and .NET. Use this table as your translation layer.

| Node / TS / NestJS | C# / .NET | Note |
| --- | --- | --- |
| `node`, V8 | .NET runtime (CLR), JIT | Compiled to IL, then JIT to native code |
| `npm` / `package.json` | NuGet / `.csproj` | `dotnet add package Foo` |
| `npx tsc`, `npm run` | `dotnet build`, `dotnet run`, `dotnet watch` | `dotnet watch` ≈ nodemon |
| Monorepo / workspaces | Solution (`.sln` / `.slnx`) with several projects | One project per layer is common |
| `interface` / `type` (structural) | `interface`, `class`, `record` (nominal) | Shape alone does not make types compatible |
| `number` | `int`, `long`, `decimal`, `double` | Use `decimal` for money |
| `T \| null`, `strictNullChecks` | Nullable reference types `string?` | On by default in new projects |
| `?.`, `??` | `?.`, `??`, `??=` | Same syntax |
| `Promise<T>`, `async/await` | `Task<T>`, `async/await` | Pass `CancellationToken` through |
| Array methods `.map/.filter/.reduce` | LINQ `.Select/.Where/.Aggregate` | LINQ is lazy until enumerated |
| `class-validator` DTOs | Data annotations / FluentValidation | .NET 10 Minimal APIs validate built in |
| Nest `@Module`, providers | `builder.Services.AddScoped<...>()` | Scoped ≈ Nest REQUEST scope |
| `@Controller`, `@Get()` | `[ApiController]`, `[HttpGet]` or `app.MapGet()` | Attributes ≈ decorators |
| Express middleware | ASP.NET Core middleware pipeline | `app.Use...()`, order matters |
| Nest Guards | Authorization policies, `[Authorize]` | |
| Nest Interceptors / Pipes | Filters, endpoint filters, model binding | |
| `process.env`, `dotenv` | `IConfiguration`, `appsettings.json`, Options pattern | User Secrets for local dev |
| TypeORM / Prisma | EF Core | Migrations via `dotnet ef` |
| Jest / Vitest | xUnit (+ NSubstitute or Moq) | `dotnet test` |
| Supertest | `WebApplicationFactory<T>` | In-memory integration tests |
| Winston / Pino | `ILogger<T>` (+ Serilog) | Structured logging built in |
| Swagger in Nest | OpenAPI (`Microsoft.AspNetCore.OpenApi`) + Scalar UI | Swashbuckle is no longer in templates |

**Biggest mental shifts:** static nominal typing everywhere (no `any`), value types vs reference types (`struct` vs `class`), real multithreading (no single event loop), and DI lifetimes that can bite you (never inject a Scoped service into a Singleton).

## Week 1 — C# language fundamentals

Goal by Friday: write idiomatic C# without looking up syntax, and explain how it differs from TypeScript. Everything this week runs as console apps or .NET 10 file-based apps (`dotnet run hello.cs`, no project file needed).

### Day 1 — Tooling and the basics

- `dotnet new console`, project anatomy (`.csproj`, `Program.cs`, top-level statements), `dotnet build/run/watch`
- Types: `int`, `long`, `decimal`, `double`, `bool`, `char`, `string`; `var`; string interpolation `$"..."` and raw strings `"""`
- Control flow: `if`, `switch`, `for`, `foreach`, `while`; arrays and `List<T>`
- Build: a CLI tip calculator that reads input with `Console.ReadLine()` and parses with `int.TryParse`

### Day 2 — Classes, records, structs

- Classes, constructors, primary constructors, properties (`get; set; init;`), access modifiers (`public`, `private`, `internal`, `protected`)
- `record` for immutable DTOs (≈ a TS `type` with value equality), `with` expressions
- Value vs reference types: `struct` vs `class`, stack vs heap, why `==` behaves differently
- `static` members, `const` vs `readonly`, namespaces and `using`
- Build: model a small library domain (Book, Member, Loan) with records and classes

### Day 3 — Interfaces, inheritance, generics, nullability

- Interfaces, abstract classes, `virtual`/`override`, `sealed`; composition over inheritance
- Generics `List<T>`, `Dictionary<TKey,TValue>`, constraints `where T : class`
- Nullable reference types: `string?`, `!`, `?.`, `??`, compiler warnings as your new `strictNullChecks`
- Enums and pattern matching: `switch` expressions, property and list patterns, `is not null`
- Build: an `IRepository<T>` interface with an in-memory implementation for the library domain

### Day 4 — Collections and LINQ

- `List`, `Dictionary`, `HashSet`, `IEnumerable<T>` vs `IList<T>` vs `IReadOnlyList<T>`
- LINQ: `Where`, `Select`, `OrderBy`, `GroupBy`, `First/FirstOrDefault`, `Any`, `Sum`, `ToList`; deferred execution
- Lambdas, `Func<T>`, `Action<T>`, delegates and events (≈ callbacks and EventEmitter)
- Extension methods, and C# 14 extension members (`extension` blocks)
- Build: 15 LINQ katas on a seeded list of loans (overdue books, top borrowers, totals by month)

### Day 5 — Async, exceptions, review

- `Task`, `Task<T>`, `async/await`, `Task.WhenAll` (≈ `Promise.all`), `CancellationToken`, why to avoid `.Result` and `async void`
- Exceptions: `try/catch/finally`, custom exceptions, `using` / `IDisposable` / `await using`
- `HttpClient` + `System.Text.Json` to call a public API and deserialize to records
- Review: redo the Day 3 and Day 4 exercises from scratch; list what still feels unclear
- Build: an async console app that fetches data from 3 endpoints in parallel and prints a summary

## Week 2 — ASP.NET Core Web API + EF Core (SQL Server)

Goal by Friday: a CRUD Web API for the library domain, backed by SQL Server through EF Core, with migrations, validation and OpenAPI docs. This is where your NestJS experience pays off most.

### Day 6 — First Web API

- `dotnet new webapi --use-controllers`; read `Program.cs` line by line (builder → services → app → middleware → `Run`)
- Controllers vs Minimal APIs: build the same endpoint both ways; ask the team which style the project uses
- Routing, `[FromRoute]`, `[FromQuery]`, `[FromBody]`, return types `IActionResult`, `ActionResult<T>`, `TypedResults`
- OpenAPI + Scalar UI to test endpoints; `.http` files in the IDE
- Build: `/books` GET/POST/PUT/DELETE against the in-memory repository from Day 3

### Day 7 — Dependency injection and configuration

- Service lifetimes: Transient, Scoped, Singleton (compare to Nest DEFAULT and REQUEST scopes); constructor injection
- `appsettings.json`, `appsettings.Development.json`, environment variables, User Secrets
- Options pattern: `IOptions<T>` bound to a config section (≈ Nest `ConfigService`)
- `ILogger<T>` and structured logging
- Build: move business logic into a `BookService` behind an interface; inject config for page size

### Day 8 — EF Core with SQL Server

- `DbContext`, `DbSet<T>`, entity configuration (conventions, data annotations, Fluent API)
- Connection string to the Docker SQL Server; `AddDbContext` registration (Scoped)
- Migrations: `dotnet ef migrations add`, `dotnet ef database update`; read the generated SQL
- Relationships: one-to-many (Member → Loans), many-to-many; navigation properties
- Build: replace the in-memory repo with EF Core; seed data

### Day 9 — Querying well

- LINQ to Entities, `Include` / `ThenInclude`, projection with `Select` to DTOs
- `AsNoTracking`, change tracking, `SaveChangesAsync`; the N+1 problem and how to spot it in logs
- Pagination, filtering, sorting; transactions; raw SQL with `FromSql` when needed
- Build: `GET /members/{id}/loans` with paging and filters; log the generated SQL and tune it

### Day 10 — Validation, errors, review

- Validation: data annotations, Minimal API built-in validation in .NET 10, or FluentValidation (check which the team uses)
- Global error handling: `IExceptionHandler`, `ProblemDetails` (RFC 7807) responses
- Status codes and conventions: 201 with `CreatedAtAction`, 404, 409, 422
- Review: rebuild one endpoint end to end from memory
- Build: add validation + consistent error responses to every endpoint

## Week 3 — Production patterns, testing, capstone

Goal by Friday: a tested, authenticated, layered API you can walk a teammate through, plus a list of questions for your first day on the project.

### Day 11 — Solution structure and architecture

- Multi-project solutions: `dotnet new sln`, class libraries, project references
- Clean / layered architecture: Api → Application → Domain ← Infrastructure (compare with Nest modules)
- Common patterns you may meet: Repository vs using `DbContext` directly, CQRS with MediatR, Result pattern, mapping (manual or Mapster/AutoMapper)
- Build: split the Week 2 API into 4 projects without changing behaviour

### Day 12 — Testing

- xUnit: `[Fact]`, `[Theory]` + `[InlineData]`, Arrange-Act-Assert, `dotnet test`
- Mocking with NSubstitute or Moq; assertions (built-in, Shouldly or FluentAssertions; check licensing with the team)
- Integration tests with `WebApplicationFactory<Program>` (≈ Supertest) and Testcontainers for a real SQL Server
- Build: unit tests for `BookService`, 3 integration tests for the `/books` endpoints

### Day 13 — Auth and security

- Authentication vs authorization; JWT bearer setup, `[Authorize]`, roles and policies (≈ Nest Guards)
- ASP.NET Core Identity basics, or Entra ID / an external IdP (ask what the project uses)
- CORS, HTTPS, rate limiting middleware, secrets management
- Build: protect write endpoints with JWT; allow anonymous reads

### Day 14 — Capstone: background work and delivery

- Background jobs: `BackgroundService` / `IHostedService` (≈ a Node worker or cron)
- `IHttpClientFactory` and resilience (`Microsoft.Extensions.Http.Resilience`); caching with `HybridCache`
- Health checks, Dockerfile for the API, `docker compose` with SQL Server
- Build: a nightly job that flags overdue loans; run the whole stack with one `docker compose up`

### Day 15 — Polish and prepare for the project

- Code review of your own capstone: naming conventions (PascalCase members, `_camelCase` fields, `Async` suffix), `.editorconfig`, analyzers
- Performance basics: `async` all the way down, avoid blocking calls, `IAsyncEnumerable`, when `Span<T>` matters
- Read the project's repo if you have access: `Program.cs`, the `.csproj` files, `appsettings`, test setup
- Write your first-week questions list (architecture, branching, CI/CD, environments, coding standards)

## Resources and progress

One main tutorial per week, plus a focused doc for each day. Official Microsoft docs come first because they are current for .NET 10; the video course and books are optional backups.

**Before Day 1 (30 min)**

- [Roadmap for JavaScript and TypeScript developers learning C#](https://learn.microsoft.com/dotnet/csharp/tour-of-csharp/tips-for-javascript-developers) — Microsoft's own TS → C# bridge; read it first

**Week 1 — C# language**

| Day | Tutorial | Why |
| --- | --- | --- |
| Main | [C# beginner tutorials (interactive)](https://learn.microsoft.com/dotnet/csharp/tour-of-csharp/tutorials/) then [C# fundamentals](https://learn.microsoft.com/dotnet/csharp/fundamentals/program-structure/) | Step-by-step lessons, then the deeper reference |
| 1 | [A tour of C#](https://learn.microsoft.com/dotnet/csharp/tour-of-csharp/overview) | One-page overview of the whole language |
| 2–3 | [Type system](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/), [Records](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/records), [Nullable reference types](https://learn.microsoft.com/dotnet/csharp/fundamentals/null-safety/nullable-reference-types), [Pattern matching](https://learn.microsoft.com/dotnet/csharp/fundamentals/patterns/pattern-matching) | Classes vs structs vs records, null safety, `switch` expressions |
| 4 | [LINQ overview](https://learn.microsoft.com/dotnet/csharp/linq/) | Query syntax vs method syntax, deferred execution |
| 5 | [Asynchronous programming](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/) | `Task`, `async/await`, `WhenAll` |
| Extra | [What's new in C# 14](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-14), [Exercism C# track](https://exercism.org/tracks/csharp) | Newest syntax; extra katas if a day runs short |

**Week 2 — Web API + EF Core + SQL Server**

| Day | Tutorial | Why |
| --- | --- | --- |
| Main | [Julio Casal — ASP.NET Core Full Course for Beginners (YouTube, free)](https://www.classcentral.com/course/youtube-asp-net-core-full-course-for-beginners-288264) | Builds a full API: DTOs, CRUD, route groups, EF Core, config. Watch at 1.5x |
| 6 | [Tutorial: Create a controller-based web API](https://learn.microsoft.com/aspnet/core/tutorials/first-web-api) and [Minimal API tutorial](https://learn.microsoft.com/aspnet/core/tutorials/min-web-api) | Official .NET 10 versions of both styles |
| 7 | [Dependency injection in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection), [Options pattern](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options) | Lifetimes and typed config |
| 8 | [EF Core: Getting started](https://learn.microsoft.com/ef/core/get-started/overview/first-app), [Migrations overview](https://learn.microsoft.com/ef/core/managing-schemas/migrations/) | DbContext, migrations, SQL Server provider |
| 9 | [Querying data](https://learn.microsoft.com/ef/core/querying/), [Efficient querying](https://learn.microsoft.com/ef/core/performance/efficient-querying) | `Include`, projections, N+1, `AsNoTracking` |
| 10 | [Handle errors in APIs](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling-api) | `ProblemDetails`, `IExceptionHandler` |

**Week 3 — Architecture, testing, auth, delivery**

| Day | Tutorial | Why |
| --- | --- | --- |
| 11 | [Architecting Modern Web Apps with ASP.NET Core (free e-book)](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/) + [Jason Taylor's Clean Architecture template](https://github.com/JasonTaylorDev/CleanArchitecture) | Why layers exist, and a real .NET 10 solution to read |
| 12 | [Unit testing C# with xUnit](https://learn.microsoft.com/dotnet/core/testing/unit-testing-csharp-with-xunit), [Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests), [Testcontainers + ASP.NET Core guide](https://docs.docker.com/guides/testcontainers-dotnet-aspnet-core/) | Unit → `WebApplicationFactory` → real SQL Server in a container |
| 13 | [Configure JWT bearer authentication](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication), [Policy-based authorization](https://learn.microsoft.com/aspnet/core/security/authorization/policies) | Nest Guards equivalent |
| 14 | [Background tasks with hosted services](https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services), [Health checks](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks) | Workers and readiness probes |
| 15 | Re-read your notes + the project's repo | Consolidation |

**Optional paid deep dives:** *C# 14 and .NET 10* by Mark J. Price (Packt) covers the whole language and web stack in one book; [Pluralsight's ASP.NET Core 10 path](https://www.pluralsight.com/paths/aspnet-core-10) if HTD provides a licence.

Note: .NET 11 and C# 15 shipped in November 2026. Most tutorials above apply to both, but confirm with the team which version the project targets.

### Progress checklist

- [x] Setup done: SDK, IDE, SQL Server in Docker, repo
- [x] Week 1: console apps for Days 1–5 committed
- [ ] Can explain value vs reference types and nullable reference types
- [ ] Can write LINQ queries without looking them up
- [x] Week 2: CRUD API on SQL Server with migrations
- [ ] Can explain DI lifetimes and why Scoped-in-Singleton breaks
- [x] Week 3: layered solution with unit + integration tests
- [x] JWT auth, background job and Docker compose working
- [x] First-week questions list ready for the project ([first-week-questions.md](first-week-questions.md))

If a day runs over, cut the "Build" stretch goals, not the review days (5, 10, 15). Those days are what make the rest stick.

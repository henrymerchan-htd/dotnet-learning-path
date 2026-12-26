# Day 15 overview: polish and prepare for the project

Solution: [`week3-production/day15/Library`](../week3-production/day15/Library). It's the Day 14 solution ([overview](day14-overview.md)) after a self-review: naming fixes, an `.editorconfig`, the .NET analyzers in the build, and `dotnet format`. It has its own User Secrets and database (`LibraryDay15`) and a Docker stack named `library-day15`. **145 tests, 0 warnings**, with the analyzers on.

We ran the **short version** of the day. The Library code is practice; the real goal is the first weeks on the real project. So the time went to the tools and habits that carry over (Steps 2–4), reading an unknown repo (Step 6) and a .NET questions list (Step 7). The full capstone review (Step 5) was skipped.

## 1. What changed in the code

| Change | Why |
| --- | --- |
| **Day 14 fix:** the job tests take `TestContext.Current.CancellationToken` per test (also fixed in `day14/`) | The 10 s `Timeout` added at the end of Day 14 left **3 warnings** (`xUnit1069`): a token saved in the constructor isn't the one that fires at the timeout. Day 14 was committed with them while the docs said "0 warnings" |
| `BookCatalogService.cs` split into `IBookCatalogService.cs` + `BookCatalogResults.cs` + the class | It held 4 types, unlike every other service (`IXxxService.cs`, `XxxResults.cs`) |
| 2 tests renamed to `Method_Situation_Result` | `RateLimit_TwoUsers_EachHasTheirOwnLimit`, `FindAsync_SpecialCharacters_AreEscapedInTheQuery` |
| **`.editorconfig`** (new) | Naming rules (`_camelCase`, `I` prefix, `Async` suffix, PascalCase constants), style (file-scoped namespaces, braces, unused usings), per-folder exceptions, and every switched-off analyzer **with its reason** |
| **`Directory.Build.props`** (new) | For all 6 projects: `AnalysisLevel` latest-recommended, `EnforceCodeStyleInBuild`, `TreatWarningsAsErrors` **only when `CI=true`** |
| 5 × `ToString()` / `Parse()` → `CultureInfo.InvariantCulture` (CA1305) | Two were real: the `member_id` claim comparison and the **`Retry-After` header** could change format with the server's language |
| `dotnet format` | Removed unused `using`s, added `{ }` to one-line `if`s, one property per line in an object initializer |
| `Dockerfile` copies `Directory.Build.props` + `.editorconfig` | Otherwise the image would be built **without** the shared settings |
| `compose.yaml`: `library-day15`, image `library-api:day15` | No clash with the Day 14 stack |

## 2. Step 2: naming conventions (C# vs TypeScript)

| What | C# | TypeScript habit |
| --- | --- | --- |
| Classes, records, enums | `PascalCase` | same |
| Interfaces | `IPascalCase` | usually no `I` |
| **Methods, properties** | **`PascalCase`** (`GetByIdAsync`, `book.Title`) | `camelCase` |
| Private fields | `_camelCase` | `private repo` |
| Parameters, locals | `camelCase` | same |
| Constants | `PascalCase` | `UPPER_SNAKE_CASE` |
| Async methods | `...Async` (except controller actions: MVC strips the suffix) | no suffix |
| Files / namespaces | file = type name; namespace = folder path | `kebab-case.role.ts` |
| Tests | `Method_Situation_Result` | `it('...')` |

JSON still comes out `camelCase`: the serializer converts the names. Team style beats any default: follow the repo.

## 3. Step 3: `.editorconfig` + analyzers

| What the build found (after turning them on) | Count | Decision |
| --- | --- | --- |
| CA1305 culture-dependent `ToString()` / `Parse()` | 5 | **fixed** |
| IDE0005 unused usings, IDE0011 missing braces | 17 | **auto-fixed** (`dotnet format`) |
| CA1707 underscores in names (test names) | 88 | off for `tests/` (our naming style) |
| CA1711 type name ending in "Collection" (xUnit) | 1 | off for `tests/` |
| CA1848 / CA1873 slow logging calls | 37 | suggestion (matters only on hot paths: `[LoggerMessage]`) |
| CA1716 parameter named like a VB keyword | 1 | off (C#-only) |
| CA1816 `Dispose` pattern in a test class | 1 | made the class `sealed` |

The same mistake behaves differently locally and in CI:

```
dotnet build          → 1 Warning        (keep working)
CI=true dotnet build  → 1 Error, Build FAILED   (the PR can't merge)
```

## 4. Step 4: async all the way (a demo, outside the repo)

The same 0.5 s wait, 300 requests at once, a fresh app each time:

| Code | Total | Median | Failed | Pool threads |
| --- | --- | --- | --- | --- |
| `await Task.Delay(500)` | 0.6 s | 0.5 s | 0 | 13 |
| `Task.Delay(500).Wait()` | 3.8–4.3 s | 3.4–3.7 s | 0 and 41 (two runs) | 74–77 |

**Thread pool starvation:** a blocked thread can't serve anyone else, and .NET adds threads only a few per second. Node has one thread and can't block on a Promise, so this is the classic Node → .NET bug: fine on a laptop, frozen under load.

| ❌ | ✅ |
| --- | --- |
| `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` | `await` |
| `Thread.Sleep` | `await Task.Delay(ms, ct)` |
| `ToList()`, `SaveChanges()` on EF queries | `ToListAsync(ct)`, `SaveChangesAsync(ct)` |
| `async void` | `async Task` |

Our code has none of the ❌ (checked by a scan). Also: `IAsyncEnumerable<T>` streams big results row by row; `Span<T>` avoids copies in hot loops. Measure (BenchmarkDotNet) before optimizing.

## 5. Step 6: reading an unknown .NET repo (practised on `dotnet/eShop`)

| # | Open | It tells you |
| --- | --- | --- |
| 1 | `README.md`, `CONTRIBUTING.md` | how to run it, prerequisites |
| 2 | `global.json` | **which SDK to install** (eShop: 11.0.100; this Mac has 10.0.404 → nothing builds yet) |
| 3 | `.slnx` / `.sln` / `.slnf` | the projects (eShop: 19 in `src/`, 9 in `tests/`; `.slnf` = a filtered subset) |
| 4 | `Directory.Build.props` / `.targets` | rules for every project (eShop: `TreatWarningsAsErrors` always) |
| 5 | `Directory.Packages.props` | **central package versions** (71); `.csproj` files have no versions |
| 6 | `.editorconfig`, `nuget.config` | style rules; allowed package sources |
| 7 | the entry point: AppHost / `Program.cs` | what runs and what depends on what (eShop: Redis, RabbitMQ, Postgres × 4 databases, 7 services, a YARP gateway) |
| 8 | one service, top to bottom | `Program.cs` → `AddApplicationServices()` → `Apis/` → MediatR → Domain / Infrastructure |
| 9 | `appsettings*.json`, `UserSecretsId` | local configuration (eShop: Aspire injects connection strings) |
| 10 | `Migrations/` folders | who owns which schema |
| 11 | `tests/` | test tools (eShop: MSTest **and** xUnit v3, NSubstitute, `WebApplicationFactory`, Playwright) |
| 12 | `.github/workflows` / `azure-pipelines.yml` | what must pass before a merge |

Then: install → `dotnet build` (0 errors) → `dotnet test` → run → trace one request end to end.

**A review finding in a Microsoft repo:** `<NoWarn>NU1901;NU1902;NU1903;NU1904</NoWarn>` hides every vulnerable-package warning (the NU1903 we fixed on Day 13). It's worth asking who checks them instead.

New things eShop uses that we didn't build: **.NET Aspire** (compose in C# + a dashboard), **Central Package Management**, **RabbitMQ integration events**, **OpenTelemetry**, **API versioning**, **YARP**.

## 6. Step 7: the questions list

[first-week-questions.md](first-week-questions.md): **.NET-specific** questions only (general process questions work as in any team).

- **6 ⭐ day-1 questions**: SDK, private NuGet feed, how to run it, local secrets, auth tokens, IDE.
- **A library map**: 27 concerns (ORM, validation, mediator, mapping, logging, auth, HTTP, caching, jobs, messaging, testing…), each with the common .NET options, what we already know, and a column to fill in.
- **Licence warnings**: MediatR, AutoMapper, FluentAssertions and Duende moved to commercial licences.
- Deeper questions per topic: architecture, EF Core, DI/config, testing, auth, build tooling.
- A "find out yourself" table.

## 7. Quick reference

```bash
dotnet format                         # fix style (like prettier --write)
dotnet format --verify-no-changes     # CI: fail if anything would change
dotnet build -warnaserror             # see what CI would fail on
CI=true dotnet build                  # our Directory.Build.props: warnings → errors
dotnet list package --vulnerable --include-transitive
```

```xml
<!-- Directory.Build.props: shared by every project below this folder -->
<AnalysisLevel>latest-recommended</AnalysisLevel>
<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
<TreatWarningsAsErrors Condition="'$(CI)' == 'true'">true</TreatWarningsAsErrors>
```

```ini
# .editorconfig: a rule, and an exception per folder (with a reason)
dotnet_naming_style.underscore_camel.required_prefix = _
[tests/**.cs]
dotnet_diagnostic.CA1707.severity = none   # test names use underscores on purpose
```

### NestJS → .NET (new today)

| NestJS | .NET |
| --- | --- |
| `.eslintrc` + `.prettierrc` | `.editorconfig` (+ the analyzers) |
| `eslint --fix` / `prettier --write` | `dotnet format` |
| `tsconfig.base.json` shared settings | `Directory.Build.props` |
| one `package.json` with versions | `Directory.Packages.props` (Central Package Management) |
| `.nvmrc` / `engines` | `global.json` |
| `npm audit` | `dotnet list package --vulnerable` |
| "don't block the event loop" | "don't block a thread": no `.Result` / `.Wait()` |
| `docker-compose.yml` for local services | `docker compose` or .NET Aspire's AppHost |

## 8. The three weeks in one table

| Week | Days | What you can now do |
| --- | --- | --- |
| 1: C# | 1–5 | types, records, nullability, pattern matching, LINQ, async/await |
| 2: Web API | 6–10 | controllers / Minimal APIs, DI and options, EF Core + SQL Server + migrations, querying and performance, validation + ProblemDetails |
| 3: Production | 11–15 | Clean Architecture in 4 projects, 145 unit + integration tests (Testcontainers), JWT auth + policies, a background job, resilient HTTP, HybridCache, health checks, Docker Compose, analyzers, reading a real repo |

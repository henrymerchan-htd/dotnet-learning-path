# dotnet-learning

Study workspace for a 3-week C# / .NET 10 plan, aimed at developers coming from Node / TypeScript / NestJS. One folder per day, each with small runnable projects and comments explaining the code.

- **Learn interactively:** the [`/tutor` skill](#learn-with-claude-the-tutor-skill) in Claude Code gives you each day's exercise, hints, a code check and quizzes
- **The plan:** [docs/learning-plan.md](docs/learning-plan.md): daily topics, builds and links to the official docs
- **Node → C# notes:** [docs/node-vs-csharp.md](docs/node-vs-csharp.md): one-line translations for every new idea
- **Day 8 overview:** [docs/day08-overview.md](docs/day08-overview.md): how the Web API + EF Core files connect, one line per file
- **Day 9 overview:** [docs/day09-overview.md](docs/day09-overview.md): DTOs, query classes, N+1, indexes, transactions, raw SQL
- **Day 10 overview:** [docs/day10-overview.md](docs/day10-overview.md): request DTOs, validation, ProblemDetails, global exception handlers
- **Day 11 overview:** [docs/day11-overview.md](docs/day11-overview.md): the same API split into 4 projects (Clean Architecture), DI per layer, migrations across projects
- **Day 12 overview:** [docs/day12-overview.md](docs/day12-overview.md): xUnit unit tests, NSubstitute fakes, `WebApplicationFactory` integration tests, Testcontainers SQL Server
- **Day 13 overview:** [docs/day13-overview.md](docs/day13-overview.md): JWT bearer auth, `[Authorize]` and policies, resource-based authorization, CORS, HTTPS/HSTS, rate limiting
- **Day 14 overview:** [docs/day14-overview.md](docs/day14-overview.md): a nightly `BackgroundService`, `IHttpClientFactory` + resilience, `HybridCache`, health checks, Dockerfile, `docker compose` for the whole stack
- **Day 15 overview:** [docs/day15-overview.md](docs/day15-overview.md): naming conventions, `.editorconfig` + analyzers + `dotnet format`, async pitfalls (thread pool starvation demo), how to read an unknown .NET repo
- **First-week .NET questions:** [docs/first-week-questions.md](docs/first-week-questions.md): which libraries and patterns the team uses (ORM, validation, MediatR, mapping, logging, auth, testing…), with the common options for each

```
dotnet-learning/
├── .claude/
│   ├── CLAUDE.md             context every Claude Code session reads (who the learner is, repo map, rules)
│   └── skills/tutor/         the /tutor skill: SKILL.md (modes), days.md (exercises), quizzes.md
├── practice/                 YOUR attempts, one folder per day (git-ignored except its README)
├── docs/
│   ├── learning-plan.md      the 3-week plan
│   ├── node-vs-csharp.md     "in Node I'd do X, in C# it's Y"
│   ├── day08..15-overview.md how each day's API files connect
│   └── first-week-questions.md   questions for the first week on the project
├── global.json               pins the .NET 10 SDK (even if .NET 11 is installed)
├── docker-compose.yml        local SQL Server for Week 2+ (password in a git-ignored .env)
├── .env.sample               copy to .env and choose the SA password
├── setup.sh                  installs/checks everything below
├── week1-csharp/day01..day05 the language (console apps)
├── week2-webapi/day06..day10 ASP.NET Core Web API + EF Core
└── week3-production/day11..day15
```

## Learn with Claude: the `/tutor` skill

The day folders are **finished solutions**. Reading them is useful, but you learn much more by **building each day yourself first** and then comparing. The `/tutor` skill in [Claude Code](https://claude.com/claude-code) guides you through that: it gives you the exercise step by step, hints instead of answers, checks your code against the reference, and quizzes you.

**Start:** open Claude Code in the repo root (`claude`) and type `/tutor`. The skill and the project context load automatically from `.claude/`.

| Command | What happens |
| --- | --- |
| `/tutor` or `/tutor status` | Where you are: which days look done, what to do next |
| `/tutor day 9` | Starts Day 9: the goal, what's new compared with NestJS, and **step 1** of the exercise. You build it in `practice/day09/` |
| `/tutor next` | The next step of the current exercise (one at a time) |
| `/tutor hint` | One hint for the current step, never the full solution |
| `/tutor check` | Builds your `practice/dayNN/` code and reviews it against the reference: ✅ what's right, ⚠️ what's missing, 💡 the .NET way |
| `/tutor solution` | Only now: walks you through the reference solution and **why** it's written that way |
| `/tutor quiz 11` | 5 questions on Day 11, one at a time, with feedback and a score |
| `/tutor explain HybridCache` | A short, simple explanation: an analogy, a table, the real code from this repo, the NestJS equivalent |
| `/tutor compare 13 14` | What changed between two days, file by file |

You can also just talk normally ("I'm stuck on the migration", "why Scoped and not Singleton?"); the tutor stays in the same style.

**A typical day:**

```
/tutor day 8          → goal + step 1
...write code in practice/day08/...
/tutor hint           → when stuck
/tutor next           → step 2, 3, ...
/tutor check          → review against week2-webapi/day08
/tutor quiz 8         → 5 questions
```

**How it's built** (edit these files to improve the tutor; they're committed so every teammate gets the same tutor):

| File | What it holds |
| --- | --- |
| `.claude/CLAUDE.md` | Context for every session: the learner comes from NestJS, explain simply and step by step, the repo map, and the rules (no secrets in git or in the chat, commit only when asked, no AI attribution on commits, don't edit the reference solutions) |
| `.claude/skills/tutor/SKILL.md` | The tutor itself: the modes above, how `check` reviews code, and the rule **"never show the solution before the learner has tried"** |
| `.claude/skills/tutor/days.md` | For each of the 15 days: the goal, the exercise steps, the reference folder and the key ideas |
| `.claude/skills/tutor/quizzes.md` | 5 questions per day with model answers (for the tutor, not for you) |
| `practice/` | Your workspace. Everything except its README is git-ignored, so your attempts never end up in the repo |

Personal Claude settings go in `.claude/settings.local.json` (git-ignored).

## How to run any example

Every folder with a `.csproj` file is a project. From the repo root:

```bash
dotnet run --project week1-csharp/day04/linq-katas
```

or `cd` into the folder and run `dotnet run` (or `dotnet watch` for the Web APIs, which restarts on every save).
Projects that read input (`tip-calculator`, `calculator-exercise`) need a real terminal, not the debugger.

## Study index

### Week 1 — C# language

| Day | Project | What it shows |
| --- | --- | --- |
| 1 | `day01/Hello` | First program, strings and string methods |
| 1 | `day01/numbers` | `int`, `double`, `decimal`, operator precedence |
| 1 | `day01/types-and-strings` | All built-in types, `var`, interpolation, raw strings `"""`, `switch` statement vs expression, loops |
| 1 | `day01/branches-loops` | `if`, `&&`/`\|\|`, `while`, `do-while`, `for`, nested loops |
| 1 | `day01/list` | `List<T>` basics |
| 1 | `day01/calculator-exercise` | Reading input, `switch` |
| 1 | `day01/tip-calculator` | **Build:** CLI tip calculator with `Console.ReadLine` + `TryParse` |
| 1 | `day01/tuples-and-types` | Tuples, `with`, a first `record` |
| 1 | `day01/pattern-matching` | Parsing text, `is` patterns, iterator (`yield return`), `switch` expression |
| 2 | `day02/classes` | A class with a primary constructor |
| 2 | `day02/methods` | 16 ways to write a method: expression-bodied, `params`, `out`, `ref`, lambdas, generics, async, extension methods, `Func`-heavy signatures |
| 2 | `day02/types-in-depth` | Encapsulation, `get/set/init`, primary constructors, records, `struct` vs `class`, `==`, `static`, `const` vs `readonly`, access modifiers |
| 2 | `day02/library-domain` | **Build:** Book / Member / Loan with classes, records and a record struct |
| 3 | `day03/inheritance-and-interfaces` | `abstract`, `virtual`/`override`, interfaces, `sealed`, composition over inheritance |
| 3 | `day03/generics-and-nullability` | `List<T>`, `Dictionary`, generic methods/classes, constraints, `string?`, `?.`, `??`, `??=`, `!` |
| 3 | `day03/patterns-advanced` | Enums, relational/logical/type/property/list patterns |
| 3 | `day03/library-repository` | **Build:** `IRepository<T>` + in-memory implementation |
| 4 | `day04/collections` | Array, `List`, `Dictionary`, `HashSet`, `IEnumerable` vs `IList` vs `IReadOnlyList` |
| 4 | `day04/linq-katas` | **Build:** 15 LINQ katas on loans + deferred execution |
| 4 | `day04/delegates-events-extensions` | `Func`/`Action`, custom delegates, events, extension methods, C# 14 `extension` blocks |
| 5 | `day05/async-programming` | `Task`, `async`/`await`, `WhenAll`, `WhenAny`, errors, `CancellationToken`, a real-world example |
| 5 | `day05/exceptions-and-disposal` | `try/catch/finally`, custom exceptions, `when` filters, `throw;`, `using`, `await using` |
| 5 | `day05/http-json-parallel` | **Build:** `HttpClient` + `System.Text.Json`, 3 endpoints in parallel (needs internet) |

### Week 2 — Web API

| Day | Project | What it shows |
| --- | --- | --- |
| 6 | `day06/LibraryApi` | **Build:** controller-based CRUD API (`/api/books`), `IRepository<T>`, DI, 404/201, Swagger UI, `.http` file |
| 6 | `day06/MinimalApi` | The same CRUD as a Minimal API: route groups, `TypedResults`, `Results<Ok<T>, NotFound>` |
| 7 | `day07/LibraryApi` | **Build:** `BookService` behind an interface, Scoped vs Singleton, `appsettings` layers, `IOptions<T>` paging, `ILogger<T>`, User Secrets |
| 8 | `day08/LibraryApi` | **Build:** EF Core + SQL Server: `DbContext`, migrations, async `EfRepository<T>`, Fluent API config, relationships (one-to-many, many-to-many), `HasData` seed, SQL logging, idempotent scripts |
| 9 | `day09/LibraryApi` | **Build:** querying well: response DTOs + projections, `Include` vs `Select`, N+1, member loans, loan search (filter/sort/page), a filtered index, borrow/return with transactions, a raw SQL report (`SqlQuery<T>`, `RANK() OVER`) |
| 10 | `day10/LibraryApi` | **Build:** validation and error handling: request DTOs, data annotations + `IValidatableObject`, ProblemDetails for every error, `IExceptionHandler` (database rules → 409, anything else → a clean 500), `[ProducesResponseType]`, create member, renew loan |

### Week 3 — Production

| Day | Project | What it shows |
| --- | --- | --- |
| 11 | `day11/Library` | **Build:** the Day 10 API split into 4 projects (`Domain`, `Application`, `Infrastructure`, `Api`): project references pointing inward, `ILibraryDbContext`, `AddApplication()` / `AddInfrastructure()`, migrations with `--project` + `--startup-project`. Same behaviour as Day 10 |
| 12 | `day12/Library` | **Build:** testing: 75 tests. xUnit v3 (`[Fact]`, `[Theory]`), NSubstitute fakes for `BookService`, `WebApplicationFactory<Program>` integration tests, Testcontainers SQL Server (borrow races, unique email race, `FakeTimeProvider` for overdue loans) |
| 13 | `day13/Library` | **Build:** auth and security: JWT bearer (`dotnet user-jwts`), reads public / writes protected (secure by default), named policies + a resource-based `ActForMember` rule, 401 vs 403, CORS, HSTS, rate limiting (429), 107 tests, a Bruno collection |
| 14 | `day14/Library` | **Build:** capstone: a nightly `BackgroundService` (overdue reminders, idempotent), an Open Library typed client with `AddStandardResilienceHandler` (retry, timeouts, circuit breaker), `HybridCache` with invalidation, `/health/live` + `/health/ready`, a multi-stage `Dockerfile`, `docker compose` (SQL → migration bundle → API), 145 tests |
| 15 | `day15/Library` | **Polish:** the capstone after a self-review: naming fixes, `.editorconfig` + `Directory.Build.props` (analyzers in the build, warnings → errors in CI), `dotnet format`, culture-safe formatting (CA1305). Plus: reading the `dotnet/eShop` repo and a first-week questions list |

Each Web API has a `.http` file with every request and its expected status code. Swagger UI is at `/swagger` (Development only).

> **Day 7 User Secret.** `day07/LibraryApi` reads an optional `Library:CoversApiKey`. It isn't committed. To try it, run inside the project folder:
> `dotnet user-secrets set "Library:CoversApiKey" "any-test-value"`

> **Day 8 database.** `day08/LibraryApi` needs SQL Server running (see Setup) and the connection string in User Secrets. Inside the project folder:
> ```bash
> dotnet tool restore                      # EF Core CLI pinned in dotnet-tools.json
> dotnet user-secrets set "ConnectionStrings:Library" "Server=localhost,1433;Database=Library;User Id=sa;Password=<your SA password>;TrustServerCertificate=True"
> dotnet ef database update                # creates the database, tables and seed data
> dotnet watch                             # http://localhost:5071/swagger
> ```
> Reset to the seed data (local only): `dotnet ef database drop -f && dotnet ef database update`

> **Day 9 database.** `day09/LibraryApi` has its own User Secrets and its own database (`LibraryDay09`), so it doesn't touch Day 8's. Same steps inside its folder, with `Database=LibraryDay09` in the connection string.

> **Day 10 database.** `day10/LibraryApi` works the same way with its own User Secrets and `Database=LibraryDay10`. No new migrations: the same 5 as Day 9.

> **Day 11 database.** `day11/Library` has its own User Secrets (in `src/Library.Api`) and `Database=LibraryDay11`. The migrations live in Infrastructure, so `dotnet ef` needs two projects. From `week3-production/day11/Library`:
> ```bash
> dotnet user-secrets set "ConnectionStrings:Library" "Server=localhost,1433;Database=LibraryDay11;User Id=sa;Password=<your local password>;TrustServerCertificate=True" --project src/Library.Api
> dotnet ef database update --project src/Library.Infrastructure --startup-project src/Library.Api
> dotnet watch --project src/Library.Api   # http://localhost:5071/swagger
> ```

> **Day 12 tests.** From `week3-production/day12/Library`: `dotnet test` runs all 75 tests. **Docker must be running**: the database tests start their own throwaway SQL Server container (Testcontainers) and delete it at the end, so they never touch your databases or need User Secrets. Unit tests only: `dotnet test --project tests/Library.Application.UnitTests`. The root `global.json` opts in to the new test runner (`"test": { "runner": "Microsoft.Testing.Platform" }`). The Day 12 API itself is a copy of Day 11 and shares its User Secrets (`LibraryDay11`).

> **Day 13 auth.** `day13/Library` has its own User Secrets and database (`LibraryDay13`; run `dotnet ef database update --project src/Library.Infrastructure --startup-project src/Library.Api` once). Reads are public; writes need a token. Create dev tokens inside `src/Library.Api`:
> ```bash
> dotnet user-jwts create --name ana --role Librarian            # can do everything
> dotnet user-jwts create --name luis --claim member_id=2        # a member: own loans only
> ```
> Paste a librarian token into `@librarianToken` in `Library.Api.http`, or use the Bruno collection in `day13/Library/bruno` (copy `.env.sample` to `.env`, which is git-ignored). `dotnet test` runs 107 tests (Docker needed).

> **Day 14 capstone.** `day14/Library` has its own User Secrets and database (`LibraryDay14`; run the same `dotnet ef database update` command once). `dotnet test` runs 145 tests (Docker needed). To run **the whole stack in Docker** (no SDK or User Secrets needed), from `week3-production/day14/Library`:
> ```bash
> cp .env.sample .env          # fill in MSSQL_SA_PASSWORD and JWT_SIGNING_KEY (.env is git-ignored)
> docker compose up --build -d # SQL Server → migrations (once) → API on http://localhost:8080
> docker compose down          # stop (data kept)   |   docker compose down -v → also delete the data
> ```
> Bruno has a **Docker** environment (port 8080) next to **Local** (5071).

## Setup (about 1 hour)

### 1. Run the setup script

```bash
cd dotnet-learning
bash setup.sh
```

It installs the .NET 10 SDK (if missing), the EF Core CLI (`dotnet-ef`) and starts SQL Server in Docker.
If it says Docker is missing or not running, do step 2 and run it again.

### 2. Docker Desktop (needed from Day 8)

1. Install [Docker Desktop for Mac](https://www.docker.com/products/docker-desktop/).
2. Apple Silicon Mac: Settings → General → enable **Use Rosetta for x86_64/amd64 emulation** (SQL Server has no ARM image).
3. Run `bash setup.sh` again.

SQL Server connection (a **local, throwaway** password for the Docker container only):

| Setting  | Value                  |
| -------- | ---------------------- |
| Server   | `localhost,1433`       |
| User     | `sa`                   |
| Password | the value of `MSSQL_SA_PASSWORD` in your `.env` (git-ignored; copy `.env.sample`) |

Connection string (store it with `dotnet user-secrets`, never in `appsettings*.json`, see Day 8 above):

```
Server=localhost,1433;Database=Library;User Id=sa;Password=<your SA password>;TrustServerCertificate=True
```

Start / stop: `docker compose up -d` / `docker compose down` (data is kept in a Docker volume).

### 3. Editor setup

**VS Code:** install the **C# Dev Kit** extension.

**Cursor:** Microsoft's C# Dev Kit only works in VS Code. In Cursor:

1. Extensions → search **ReSharper** (JetBrains) → install. It gives IntelliSense, refactorings, tests and debugging.
2. If Cursor's built-in **C#** extension (anysphere) is enabled, disable it: two C# debuggers conflict, and the built-in one lags behind on C# 14 syntax.
3. Install **REST Client** (Huachao Mao) to run the `.http` files with a "Send Request" link.
4. Install **SQL Server (mssql)** or use any SQL client to browse the database.

**Rider:** works out of the box.

Tip: ReSharper and Rider are free for non-commercial use; for client work, check whether your company provides a JetBrains licence.

### 4. Check everything works

```bash
dotnet --version            # 10.0.x
dotnet ef --version         # EF Core CLI
docker ps                   # dotnet-learning-sql is running
dotnet run --project week1-csharp/day01/Hello
```

If you see the greetings printed, you're ready for Day 1.

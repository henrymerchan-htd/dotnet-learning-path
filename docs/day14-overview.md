# Day 14 overview: capstone (background work and delivery)

Solution: [`week3-production/day14/Library`](../week3-production/day14/Library). It's the Day 13 solution ([overview](day13-overview.md)) plus a nightly job, an outside HTTP API with resilience, a cache, health checks and Docker. It has its own User Secrets and database (`LibraryDay14`). **145 tests**, 0 warnings. One new migration: `AddLoanOverdueNoticeSentAt`.

## 1. The big picture

```
docker compose up -d
  ├─ sqlserver ──healthy──► migrate (EF bundle, runs once) ──exit 0──► api  (localhost:8080)
  │
  └─ api process
      ├─ HTTP requests ─► controllers ─► services ─► HybridCache (L1 memory) ─► SQL
      │                                         └─► OpenLibraryCatalog ─► resilience ─► openlibrary.org
      ├─ OverdueReminderJob (BackgroundService): sleep until 02:00 UTC ─► send reminders ─► sleep
      └─ /health/live (no checks) · /health/ready (sql + job)  ◄── Docker / Kubernetes probes
```

| Piece | One line |
| --- | --- |
| **Background job** | Code that runs inside the API on a schedule, with no HTTP request |
| **Typed `HttpClient` + resilience** | Call an outside API safely: retry, timeouts, circuit breaker; its failure → our 503, never a 500 |
| **`HybridCache`** | Remember answers (book by id 5 min, catalog 24 h); every write that changes a book removes its entry |
| **Health checks** | `live` = "restart me?" (no checks), `ready` = "send me traffic?" (SQL + job) |
| **Dockerfile** | A multi-stage recipe: SDK builds, a small runtime image runs, as a non-root user |
| **`docker compose`** | The whole stack in order, with secrets in a git-ignored `.env` |

## 2. New endpoints

| Endpoint | Who | Answers |
| --- | --- | --- |
| `GET /api/books/{id}/catalog` | anyone | 200 Open Library data · 404 "Book not found" / "Not in catalog" · 503 "Catalog unavailable" |
| `POST /api/jobs/overdue-reminders` | librarians | 200 `{ "sent": N }` · 401 · 403 (runs the nightly job now) |
| `GET /health/live` | anyone, no rate limit | always 200 while the process runs |
| `GET /health/ready` | anyone, no rate limit | 200 Healthy/Degraded · 503 Unhealthy, as JSON with each check |

`GET /api/loans` rows now include `overdueNoticeSentAt`.

## 3. New and changed files

| File | Layer | What it does |
| --- | --- | --- |
| `Entities/Loan.cs` + migration | Domain / Infrastructure | `OverdueNoticeSentAt`: when the reminder went out (null = not yet) |
| `Services/OverdueReminderService.cs` | Application | **WHAT**: find overdue loans with no reminder, **claim** each one (`UPDATE … WHERE OverdueNoticeSentAt IS NULL`), then notify |
| `Abstractions/IOverdueNotifier.cs` → `Notifications/LoggingOverdueNotifier.cs` | Application → Infrastructure | **HOW to send** (today a log line; later email) |
| `Common/DailySchedule.cs` | Application | "How long until the next 02:00 UTC?" (pure, unit tested) |
| `Options/OverdueReminderOptions.cs` | Application | `Enabled`, `RunAtUtc`, `RunOnStartup`, `BatchSize` (`"OverdueReminders"`) |
| `BackgroundJobs/OverdueReminderJob.cs` | Api | **WHEN**: a `BackgroundService`; a new DI scope per run; never lets an exception escape |
| `BackgroundJobs/OverdueReminderJobStatus.cs` | Api | The job's last result (singleton), read by the health check |
| `Controllers/JobsController.cs` | Api | "Run now" for librarians: the same service as the timer |
| `Abstractions/IBookCatalog.cs` → `Catalog/OpenLibraryCatalog.cs` | Application → Infrastructure | A **typed client**: URL, JSON, every failure → `Unavailable` |
| `Services/BookCatalogService.cs` | Application | Our database first, then the catalog (cached 24 h, "unavailable" never cached) |
| `Catalog/BookCatalogOptions.cs` | Infrastructure | Base URL, User-Agent, timeouts, retries (`"BookCatalog"`) |
| `Common/CacheKeys.cs` | Application | Every cache key and tag in one place |
| `BookService.cs`, `LoanService.cs` | Application | Read through `HybridCache`; `RemoveAsync` after create, update, delete, borrow (after the commit), return |
| `Health/OverdueReminderJobHealthCheck.cs`, `Health/HealthResponseWriter.cs` | Api | A custom `IHealthCheck` (failed run → Degraded) + the JSON answer |
| `Infrastructure/DependencyInjection.cs` | Infrastructure | `AddHybridCache`, `AddHttpClient<…>().AddStandardResilienceHandler(…)`, `AddDbContextCheck("sql")`, the notifier |
| `Program.cs` | Api | The job, its options and status, the job health check, `MapHealthChecks` × 2 with `DisableRateLimiting()` |
| `Dockerfile`, `.dockerignore` | — | Stages `build` → `bundle` → `migrator`, and `build` → `runtime` |
| `compose.yaml`, `.env.sample`, `.env` (git-ignored) | — | `sqlserver` (healthcheck: `sqlcmd SELECT 1`) → `migrate` → `api` (healthcheck: `/health/ready`) |
| `Library.Api.http`, `bruno/6 Day 14 (capstone)`, `bruno/environments/Docker.bru` | — | The new requests; Bruno runs against Local (5071) or Docker (8080) |
| Root `docker-compose.yml`, `README.md`, `.env.sample`, `.gitignore` | — | The learning SQL password moved to a git-ignored `.env` |

Packages: `Microsoft.Extensions.Http.Resilience` 11.1.0, `Microsoft.Extensions.Caching.Hybrid` 11.1.0 (the add-on family ships monthly and supports .NET 10; the core packages stay 10.0.16), `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` 10.0.16.

## 4. Tests: 107 → 145

| File | New | What it proves |
| --- | --- | --- |
| `UnitTests/Common/DailyScheduleTests.cs` | 6 | before / exactly at / after 02:00, across midnight and the year, a non-UTC "now" |
| `Jobs/OverdueReminderJobTests.cs` | 3 | with a **fake clock**: runs at 02:00, not at 01:59, then every day; a failing run doesn't stop the job and records "Degraded"; disabled → never runs |
| `Jobs/OverdueRemindersTests.cs` | 5 | real SQL: one reminder per overdue loan even when the job runs twice or **3 times at once**; not due yet / returned → none; 401 / 403 |
| `Caching/CachingTests.cs` | 6 | read first, then write, then read: borrow, return, update, delete and "cached 404 then created" never show stale data; the catalog is called once; "unavailable" isn't cached |
| `Health/HealthCheckTests.cs` | 7 | SQL down → live 200, ready 503 naming `sql`; SQL up → 200; probes are never rate limited; the job check alone |
| `Catalog/OpenLibraryCatalogTests.cs` | 9 | the typed client on a **fake network** (`StubHttpHandler`): fields, URL escaping, 404/500/503, garbage JSON, network error, caller cancelled |
| `Catalog/CatalogResilienceTests.cs` | 2 | the real resilience pipeline: a failed first try is retried (200); always failing → 503 after the retries |
| `DatabaseSmokeTests.cs` | — | 6 migrations now |

The factories set `OverdueReminders:Enabled = false`, so the job never runs by itself in tests. The job tests have a 10 s timeout: a broken schedule fails instead of hanging the run.

**Proof (breaking a rule on purpose):**

| Broken on purpose | Caught by |
| --- | --- |
| No cache invalidation after create / update / delete / borrow / return | 5 different `CachingTests` (the 107 old tests caught **none**) |
| Caching "unavailable" | `Catalog_Unavailable_IsNotCached` |
| The claim without `IS NULL` | `TwoRunsAtTheSameMoment_StillSendOneReminder` |
| The job lets exceptions escape | `WorkThrows_TheJobSurvives_AndHealthSaysDegraded` |
| `/health/live` runs the SQL check | `Live_SqlDown_StillReturns200` |
| Health probes rate limited | `HealthProbes_AreNotRateLimited` |
| The schedule runs again at exactly 02:00 (`>=` instead of `>`) | `DailyScheduleTests` + `RunsAtTwoAmUtc_ThenEveryDay` (it looped forever, so the job tests got a 10 s timeout) |
| Garbage JSON from the catalog not caught | `GarbageJson_IsUnavailable_NotAnException` |
| No retries | both `CatalogResilienceTests` |

## 5. The ideas, one line each

| Idea | Remember |
| --- | --- |
| **`BackgroundService`** | `ExecuteAsync(stoppingToken)` runs for the app's whole life. Register with `AddHostedService<T>()` (a singleton). |
| **Scope per run** | A hosted service can't take a scoped `DbContext`: inject `IServiceScopeFactory`, `CreateAsyncScope()` each run. |
| **Never let it throw** | Since .NET 8 an exception escaping `ExecuteAsync` **stops the whole app**. Catch, log, retry next time. |
| **.NET 10 change** | `StartAsync` now runs all of `ExecuteAsync` in the background, not only up to the first `await`. |
| **Idempotent job** | Running it twice must not do the work twice: a "done" column + an atomic claim. |
| **WHEN vs WHAT** | The job only schedules; the service does the work, so a button, a test and the timer share it. |
| **Bigger needs** | Several API copies or a dashboard → Hangfire / Quartz.NET, or an outside timer (Azure Functions, a Kubernetes CronJob). |
| **`IHttpClientFactory`** | Never `new HttpClient()` per call (socket exhaustion). A typed client gets a ready `HttpClient`. |
| **Standard resilience handler** | Rate limiter → total timeout → retry (back-off + jitter) → circuit breaker → attempt timeout. |
| **Circuit breaker** | After too many failures, stop calling for a while and fail in ms. Protects us and gives them time to recover. |
| **Retry only what's safe** | GET yes; "charge the card" no (unless the other side supports idempotency keys). |
| **Outside failure ≠ our 500** | Map it to 503 or degrade gracefully. |
| **`HybridCache`** | `GetOrCreateAsync(key, factory)`: cache-aside + stampede protection + L1 memory / optional L2 (Redis). |
| **Invalidation** | Remove the key **after** the save/commit. "Not found" is cached too. Don't cache failures (throw in the factory). |
| **L1 vs Redis** | L1 = this process's RAM (lost on restart, one per server). Redis = shared, survives restarts, ~1 ms away. |
| **Liveness vs readiness** | `live` = restart me? (no checks). `ready` = send me traffic? (dependencies). Healthy/Degraded 200, Unhealthy 503. |
| **Multi-stage Dockerfile** | SDK image builds; the small `aspnet` image runs only the published DLLs; `USER $APP_UID`; port 8080. |
| **Layer caching** | Copy the `.csproj` files and restore first, then the source: code edits reuse the cached restore. |
| **Config in containers** | Environment variables; `:` becomes `__` (`ConnectionStrings__Library`). |
| **Container networking** | `localhost` = the container itself. `host.docker.internal` = your Mac. In compose: the **service name** (`sqlserver`). `-p 8080:8080` = Mac:container. |
| **Migration bundle** | `dotnet ef migrations bundle` → one executable; run it once before the API (not in every API copy). |
| **`depends_on` conditions** | `service_healthy` (really ready) and `service_completed_successfully` (the migrator exited 0). |
| **Secrets** | `.env` (git-ignored) + `.env.sample` (committed). In production: Key Vault / the platform's secrets. Environment variables are visible to `docker inspect`. |

## 6. Quick reference

```csharp
// Background job
builder.Services.AddHostedService<OverdueReminderJob>();
protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    while (!stoppingToken.IsCancellationRequested)
    {
        await Task.Delay(DailySchedule.DelayUntilNext(_time.GetUtcNow(), runAt), _time, stoppingToken);
        await using var scope = _scopeFactory.CreateAsyncScope();
        try { await scope.ServiceProvider.GetRequiredService<IOverdueReminderService>().SendRemindersAsync(stoppingToken); }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "..."); }
    }
}

// Typed client + resilience
services.AddHttpClient<IBookCatalog, OpenLibraryCatalog>(c => c.BaseAddress = new Uri("https://openlibrary.org/"))
        .AddStandardResilienceHandler(o => o.Retry.MaxRetryAttempts = 2);

// HybridCache
services.AddHybridCache();
var book = await _cache.GetOrCreateAsync($"book:{id}", async ct => await LoadAsync(id, ct), tags: ["books"]);
await _cache.RemoveAsync($"book:{id}");      // after every write that changes it

// Health checks
services.AddHealthChecks().AddDbContextCheck<LibraryDbContext>("sql", tags: ["ready"]);
app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).DisableRateLimiting();
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") }).DisableRateLimiting();
```

```bash
# From week3-production/day14/Library
docker build -t library-api:day14 .                 # the API image only
cp .env.sample .env && docker compose up --build -d # the whole stack → http://localhost:8080
docker compose ps / logs -f api / down / down -v
```

### NestJS → .NET (new today)

| NestJS | .NET |
| --- | --- |
| `@nestjs/schedule` `@Cron('0 2 * * *')` | `BackgroundService` + `Task.Delay(until 02:00)` |
| BullMQ worker / a separate worker app | Hangfire / Quartz.NET / `dotnet new worker` |
| `HttpModule` + `HttpService` (axios) | `AddHttpClient<TInterface, TClient>()` (typed client) |
| `axios-retry`, `opossum` | `AddStandardResilienceHandler()` (Polly 8 inside) |
| `nock` / `msw` | a stub `HttpMessageHandler` |
| `CacheModule` + `cache-manager` (+ Redis store) | `AddHybridCache()` (+ `AddStackExchangeRedisCache` as L2) |
| `@nestjs/terminus` `HealthIndicator` | `IHealthCheck` + `MapHealthChecks` |
| `node:22` → `node:22-slim` Dockerfile | `sdk:10.0` → `aspnet:10.0` Dockerfile |
| `prisma migrate deploy` / `typeorm migration:run` in CI | EF migration bundle in a `migrate` service |

## 7. Questions to ask the team

1. How do scheduled jobs run: inside the API, a worker service, Hangfire/Quartz, Azure Functions, or Kubernetes CronJobs? What stops two copies from running the same job?
2. Which outside APIs do we call? Are there standard resilience settings (timeouts, retries, circuit breaker)? Which calls must never be retried?
3. Is there Redis? How many API copies run in production? How do we invalidate caches across them?
4. What do the liveness/readiness probes point to? What counts as "not ready"?
5. How are images built and stored (ACR, GitHub Packages)? Base image policy (chiseled, scanning)?
6. How and when do migrations run in CI/CD: bundle, idempotent SQL script, or a DBA?
7. Where do production secrets live, and how do they reach the containers?

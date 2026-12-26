# First-week .NET questions for the project

Built on Day 15 from the "Questions to ask the team" lists of Days 11–14 and the eShop repo reading. It covers only what is **specific to .NET**: versions, libraries, patterns and tooling. General process questions (branches, environments, tickets) work the same as in any NestJS team, so they're left out.

**How to use it**

1. **Look first, then ask.** Most answers are in the repo (🔎). Asking "I see MediatR 12 in `Directory.Packages.props`; are we staying on the free version?" is better than "do we use MediatR?".
2. Each topic shows the **common options**, so you recognize the answer and know what to read next. "We know it" means we used it in this learning repo.
3. Fill in the **Team uses** column as you go.

---

## ⭐ Day 1: get it building and running

| # | Question | 🔎 Look first | Answer |
| --- | --- | --- | --- |
| 1 | Which .NET version and SDK? (.NET 10 LTS, or .NET 11?) | `global.json`, `<TargetFramework>` | |
| 2 | Is there a private NuGet feed (Azure Artifacts, GitHub Packages)? How do I authenticate? | `nuget.config` | |
| 3 | How do I run it: `dotnet run`, `docker compose up`, or .NET Aspire (`aspire run`)? | README, an `*.AppHost` project | |
| 4 | Local config and secrets: User Secrets, a `.env`, `appsettings.Local.json`, Key Vault? | `UserSecretsId` in `.csproj`, `.gitignore` | |
| 5 | How do I get a local auth token? `dotnet user-jwts`, a test user in the IdP? | README, `appsettings.Development.json` | |
| 6 | IDE: Rider, Visual Studio or VS Code + C# Dev Kit? Shared settings? | `.vscode/`, `*.DotSettings` | |

---

## The library map: "what does the team use for X?"

| Concern | Common options | We know it | Team uses |
| --- | --- | --- | --- |
| **API style** | Controllers · Minimal APIs · FastEndpoints | Controllers (Day 6+), Minimal APIs (Day 6) | |
| **ORM / data access** | EF Core · Dapper · both (EF writes, Dapper reads) · ADO.NET | EF Core (Days 8–9), raw SQL (Day 9) | |
| **Database provider** | SQL Server · PostgreSQL (Npgsql) · Cosmos DB | SQL Server | |
| **Migrations** | EF migrations (bundle / SQL script / at startup) · DbUp · Flyway · a DBA | EF + bundle (Day 14) | |
| **Validation** | DataAnnotations · FluentValidation | DataAnnotations (Day 10) | |
| **Mediator / CQRS** | MediatR (**commercial since v13**) · Wolverine · Mediator (source-generated) · none | none (Day 11 tour) | |
| **Mapping** | by hand · AutoMapper (**commercial since v15**) · Mapster · Mapperly | by hand | |
| **Business errors** | exceptions · `Result<T>` (FluentResults, ErrorOr, Ardalis.Result) | result records (Day 10) | |
| **Error responses** | ProblemDetails + `IExceptionHandler` · custom middleware | ProblemDetails (Day 10) | |
| **Logging** | `ILogger` + console · **Serilog** · NLog; sinks: Seq, App Insights, Elastic | `ILogger` | |
| **Observability** | OpenTelemetry · Application Insights SDK · Aspire dashboard | — | |
| **Auth** | `AddJwtBearer` · `Microsoft.Identity.Web` (Entra ID) · ASP.NET Core Identity · Duende IdentityServer · Keycloak | JwtBearer (Day 13) | |
| **HTTP clients** | `IHttpClientFactory` typed clients · Refit · RestSharp | typed client (Day 14) | |
| **Resilience** | `Microsoft.Extensions.Http.Resilience` (Polly 8) · Polly directly | Day 14 | |
| **Caching** | `IMemoryCache` · `HybridCache` · Redis (`IDistributedCache`) · `[OutputCache]` | HybridCache (Day 14) | |
| **Background jobs** | `BackgroundService` · Hangfire · Quartz.NET · Azure Functions | BackgroundService (Day 14) | |
| **Messaging** | MassTransit · NServiceBus · Azure Service Bus SDK · RabbitMQ.Client · Wolverine | — | |
| **Real-time** | SignalR | — | |
| **API docs** | `Microsoft.AspNetCore.OpenApi` + Swagger UI / Scalar · Swashbuckle · NSwag (also generates clients) | OpenApi + Swagger UI | |
| **Testing framework** | xUnit (v2 / v3) · NUnit · MSTest | xUnit v3 (Day 12) | |
| **Mocks** | NSubstitute · Moq · FakeItEasy | NSubstitute | |
| **Assertions** | `Assert` · FluentAssertions (**paid since v8**) · Shouldly · AwesomeAssertions | `Assert` | |
| **Integration tests** | `WebApplicationFactory` · Testcontainers · Respawn · Aspire testing | WAF + Testcontainers (Day 12) | |
| **Snapshot / E2E** | Verify · Playwright for .NET | — | |
| **Code style** | `.editorconfig` + .NET analyzers · StyleCop · SonarAnalyzer · ReSharper/Rider rules | `.editorconfig` (Day 15) | |
| **Local orchestration** | `docker compose` · .NET Aspire | compose (Day 14) | |

**Licences matter.** MediatR, AutoMapper, FluentAssertions, Duende IdentityServer and some others moved to commercial licences. Ask whether the team pays, pins an old free version, or is migrating away.

---

## Architecture and code (Day 11)

1. Clean / Onion / Vertical Slice / "just folders"? The same in every service? (🔎 the solution file, `<ProjectReference>`s)
2. Repository pattern, or the `DbContext` used directly in services or handlers?
3. Exceptions or a `Result<T>` for business errors? How do they become HTTP status codes?
4. Monolith, modular monolith or microservices? How do services talk: HTTP, messages, gRPC?
5. API versioning (`Asp.Versioning`)? Route conventions (`/api/v1/...`)?

## EF Core and data (Days 8–9, 14)

1. Where do the migrations live, and how do they run in CI/CD: a bundle, an idempotent SQL script, at startup, or a DBA?
2. `AsNoTracking` by default? Split queries? Compiled queries? Any rules on `Include`?
3. When is raw SQL or Dapper allowed? Stored procedures?
4. Concurrency: `rowversion` / concurrency tokens? Transactions: explicit, or one `SaveChanges`?
5. Soft delete, audit columns (`CreatedAt`/`UpdatedBy`): global query filters, interceptors?
6. How do I reset my local database, and is there seed data?

## Dependency injection and configuration (Day 7)

1. Lifetimes: any rules on Singleton vs Scoped? (A Scoped service inside a Singleton is the classic bug.)
2. One `AddXxx()` extension per layer or feature, or everything in `Program.cs`? Scrutor or other assembly scanning?
3. Options pattern (`IOptions<T>`) with validation (`ValidateOnStart`)? Where do production settings come from: App Configuration, Key Vault, environment variables?

## Testing (Day 12)

1. xUnit v3 or v2? VSTest or Microsoft.Testing.Platform? (eShop mixes MSTest and xUnit)
2. Integration tests: Testcontainers, a shared test database, or EF InMemory (with its limits)?
3. How is test data reset: unique data per test, Respawn, a new database per run?
4. Is Docker available in CI for Testcontainers?

## Auth and security (Day 13)

1. Which IdP, and `Microsoft.Identity.Web` or plain `AddJwtBearer`?
2. Roles, policies or both? Where are the policies defined? How is a login (`oid`/`sub`) mapped to our users?
3. Rate limiting and CORS in the app (`AddRateLimiter`, `AddCors`) or at a gateway (API Management, YARP)?
4. What must never be logged (PHI/PII)? Any redaction (`Microsoft.Extensions.Compliance.Redaction`)?
5. Are vulnerable-package warnings (NU1901–NU1904) visible, or hidden with `<NoWarn>` (eShop hides them)? Who checks them?

## Build and tooling (Day 15)

1. Central Package Management (`Directory.Packages.props`)? Who approves a new package?
2. `TreatWarningsAsErrors` locally or only in CI? Which analyzers are switched off, and why?
3. `dotnet format` before pushing, or checked in CI (`--verify-no-changes`)?
4. How are Docker images built: a Dockerfile, or `dotnet publish /t:PublishContainer`? Chiseled base images?

---

## Find out yourself (no need to ask)

| Question | Where |
| --- | --- |
| .NET / C# version | `global.json`, `<TargetFramework>` |
| Packages and versions | `Directory.Packages.props` or each `.csproj`; `dotnet list package --include-transitive` |
| Which projects reference which | `<ProjectReference>` in each `.csproj` |
| What runs at startup | `Program.cs`, the AppHost, `AddXxx()` extension methods |
| Endpoints | Swagger / Scalar, `.http` files, `Map*` calls, controllers |
| What CI checks | `.github/workflows/*.yml`, `azure-pipelines.yml` |
| Style rules | `.editorconfig`, `Directory.Build.props` |

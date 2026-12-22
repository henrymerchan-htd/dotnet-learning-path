# Day 11 overview: one API, four projects (Clean Architecture)

Solution: [`week3-production/day11/Library`](../week3-production/day11/Library). It is the Day 10 API ([overview](day10-overview.md)) **split into 4 projects**, with the **same behaviour**: the same endpoints, the same 57 `.http` expectations, the same database model and the same 5 migrations. Only the **folders and the arrows between them** changed.

## 1. The big picture: four rooms, arrows point inward

```
                 ┌──────────────────────────────┐
                 │  Library.Api  (the door)     │  controllers, error handlers, Program.cs
                 │  = composition root          │  (the only place that wires everything)
                 └──────┬───────────────┬───────┘
                        │               │
                        ▼               ▼
 ┌──────────────────────────────┐   ┌──────────────────────────────┐
 │ Library.Application (brain)  │◄──│ Library.Infrastructure (hands)│
 │ services, queries, DTOs,     │   │ LibraryDbContext, EF configs, │
 │ INTERFACES (ILibraryDbContext│   │ migrations, EfRepository,     │
 │ IRepository, IReportQueries) │   │ ReportQueries (raw SQL)       │
 └──────────────┬───────────────┘   └──────────────────────────────┘
                ▼
 ┌──────────────────────────────┐
 │ Library.Domain (the heart)   │   Book, Member, Loan, Genre, LoanStatus
 │ references NOTHING           │   (plain C#: no EF, no ASP.NET)
 └──────────────────────────────┘

 Arrow = "has a ProjectReference to" = "can use the code of".
 Application → Domain · Infrastructure → Application · Api → Application + Infrastructure
```

**The one rule:** arrows point **inward** (toward Domain). Inner projects never know the outer ones. A circle (Domain → Infrastructure → … → Domain) doesn't even build (`MSB4006`).

## 2. Who does what

| Project | Role (one line) | Knows about | Packages |
| --- | --- | --- | --- |
| `Library.Domain` | **What** a library is: the entities and enums | nothing | none |
| `Library.Application` | **What the app does**: rules, use cases, DTOs. Defines the **interfaces** it needs | Domain | `Microsoft.EntityFrameworkCore` (no provider) |
| `Library.Infrastructure` | **How** it talks to the outside: SQL Server, EF, raw SQL. **Implements** the interfaces | Application, Domain | `EntityFrameworkCore.SqlServer`, `Hosting.Abstractions` |
| `Library.Api` | **The door**: HTTP in/out, error format, wiring | everything | OpenApi, SwaggerUI, `EntityFrameworkCore.Design` |

## 3. File map: where each Day 10 file went

| Day 10 (`LibraryApi/…`) | Day 11 | Namespace |
| --- | --- | --- |
| `Models/*.cs` (entities) | `Library.Domain/Entities/` | `Library.Domain.Entities` |
| `Models/LoanStatus.cs` | `Library.Domain/Enums/` | `Library.Domain.Enums` |
| `Dtos/*` (14 files) | `Library.Application/Dtos/` | `Library.Application.Dtos` |
| `Services/*` | `Library.Application/Services/` | `Library.Application.Services` |
| `Queries/Book/Loan/MemberQueries.cs` | `Library.Application/Queries/` (use `ILibraryDbContext`) | `Library.Application.Queries` |
| `Queries/ReportQueries.cs` (raw SQL) | `Library.Infrastructure/Queries/` + interface `IReportQueries` in Application | `Library.Infrastructure.Queries` |
| `Repositories/IRepository.cs` | `Library.Application/Abstractions/` | `Library.Application.Abstractions` |
| `Repositories/EfRepository.cs` | `Library.Infrastructure/Repositories/` | `Library.Infrastructure.Repositories` |
| `Options/LibraryOptions.cs`, `PagedResult` | `Library.Application/Options/`, `Common/` | |
| `Data/LibraryDbContext.cs`, `Configurations/`, `Migrations/` | `Library.Infrastructure/Data/…` | `Library.Infrastructure.Data(.Migrations)` |
| `Controllers/*`, `ErrorHandling/*`, `Program.cs`, `appsettings*`, `.http` | `Library.Api/…` | `Library.Api.*` |
| — | **new:** `Application/Abstractions/ILibraryDbContext.cs`, `IReportQueries.cs` | |
| — | **new:** `Application/DependencyInjection.cs`, `Infrastructure/DependencyInjection.cs` | |

## 4. The key pieces

### `ILibraryDbContext`: the socket

Application needs the database but must not know SQL Server. So it writes a **contract**, and Infrastructure **plugs in** the real thing:

```csharp
// Application/Abstractions: WHAT I need
public interface ILibraryDbContext
{
    DbSet<Book> Books { get; }   // + Members, Loans, Genres
    DatabaseFacade Database { get; }                 // transactions
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// Infrastructure/Data: HOW it's done
public class LibraryDbContext : DbContext, ILibraryDbContext { ... }
```

Trade-off: Application references the EF Core **package** (for `DbSet`, LINQ to SQL, `ExecuteUpdateAsync`) but **not** a database provider. This is what the popular Jason Taylor Clean Architecture template does. The "pure" alternative is a repository method for every query (much more code).

### Each layer registers its own classes

```csharp
// Program.cs: 2 lines instead of a long list
builder.Services.AddApplication();                                            // services + queries
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment); // DbContext, repos, report
```

The one tricky line in `AddInfrastructure`:

```csharp
services.AddScoped<ILibraryDbContext>(sp => sp.GetRequiredService<LibraryDbContext>());
```

"Whoever asks for `ILibraryDbContext` gets **the same** `LibraryDbContext` of this request." Without the factory (`AddScoped<ILibraryDbContext, LibraryDbContext>()`) you'd get **two** DbContexts per request, tracking different objects.

### The flow of one request (borrow a book)

```
POST /api/loans
  → LoansController         (Api)             asks DI for ILoanService
  → LoanService             (Application)     asks DI for ILibraryDbContext
  → LibraryDbContext        (Infrastructure)  the real class behind the interface
  → SQL Server

Compile time: LoanService only knows the INTERFACE.
Runtime: DI (the "phone book" filled in Program.cs) hands it the real class.
```

### EF Core migrations with two projects

The migrations live in **Infrastructure**, but the connection string (User Secrets) and the startup code live in **Api**. So `dotnet ef` needs both. From `week3-production/day11/Library`:

```bash
dotnet ef migrations list           --project src/Library.Infrastructure --startup-project src/Library.Api
dotnet ef database update           --project src/Library.Infrastructure --startup-project src/Library.Api
dotnet ef migrations has-pending-model-changes --project src/Library.Infrastructure --startup-project src/Library.Api
dotnet ef migrations add <Name>     --project src/Library.Infrastructure --startup-project src/Library.Api
```

`--project` = where the migrations are. `--startup-project` = which app to "start" to get the configuration.

When the migrations were moved, two things in the files were changed: the **namespace** and the entity type names stored as **strings** (`"LibraryApi.Models.Book"` → `"Library.Domain.Entities.Book"`). `has-pending-model-changes` confirmed the model is identical, so no new migration was needed.

## 5. How we proved nothing changed

| Check | Result |
| --- | --- |
| `dotnet build` after every step | 0 warnings, 0 errors |
| Circular reference demo (Domain → Infrastructure) | `MSB4006`, as expected (reverted) |
| `using Microsoft.EntityFrameworkCore` inside Domain | `CS0234`/`CS0246`: Domain really can't see EF (removed) |
| `dotnet list package --include-transitive` (Application) | no SqlServer, no Relational package |
| `has-pending-model-changes` | "No changes have been made to the model since the last migration" |
| Day 10 (port 5198) vs Day 11 (5199), the same `.http` file | **57/57** statuses match; **68/69** bodies identical |
| The one difference | `year: "abc"` → the 400 message contains the C# type name (`Library.Application.Dtos.CreateBookRequest` instead of `LibraryApi.Dtos…`). Possible fix: `AllowInputFormatterExceptionMessages = false`. |

## 6. The ideas, one line each

| Idea | Remember |
| --- | --- |
| **Solution (`.slnx`)** | A list of projects. `dotnet build Library.slnx` builds all of them. |
| **Class library** | A project with no `Main`: other projects reference it. |
| **Project reference** | `dotnet add A reference B` = "A can use B's code". One direction only; no circles. |
| **Clean Architecture** | Dependencies point inward. Domain in the middle, database and web at the edges. |
| **Dependency inversion** | The inner layer **writes the interface**, the outer layer **implements** it. |
| **Composition root** | `Program.cs` in Api: the only place that knows every real class. |
| **`AddXxx()` extension methods** | Each layer registers its own classes (NestJS: a module's `providers`). |
| **Implicit usings** | Web projects get more automatic `using`s than class libraries (`ILogger` needed one). |
| **Anemic vs rich domain** | Our entities are data bags (anemic). A rich model puts rules inside (`loan.Renew(days)`). |
| **Patterns at work (Step 7)** | Repository vs DbContext · CQRS + MediatR · Result pattern · mapping. Follow the team. |

## 7. NestJS → .NET (new today)

| NestJS | .NET |
| --- | --- |
| a monorepo with libs (`libs/domain`, `libs/data`) | a solution with class library projects |
| `@Module({ providers: [...] })` | `services.AddApplication()` / `AddInfrastructure()` |
| `{ provide: 'IBookRepo', useClass: TypeOrmBookRepo }` | `services.AddScoped<IRepository<Book>, EfRepository<Book>>()` |
| `{ provide: X, useExisting: Y }` | `services.AddScoped<X>(sp => sp.GetRequiredService<Y>())` |
| TypeORM entities with `@Entity()` decorators | plain Domain classes + Fluent API configs in Infrastructure |
| `typeorm migration:run -d src/data-source.ts` | `dotnet ef database update --project … --startup-project …` |
| `@nestjs/cqrs` (`CommandBus`, `@CommandHandler`) | MediatR (`IRequest`, `IRequestHandler`) |

## 8. Questions to ask the team in week one

1. Which architecture: Clean / Onion / Vertical Slice / "just folders"?
2. Repository, or the DbContext directly?
3. MediatR / CQRS? Which licence or alternative?
4. Exceptions or a `Result<T>` for business errors?
5. Mapping by hand, or AutoMapper / Mapster / Mapperly?
6. Where do the migrations live, and how are they run in CI/CD?

# Day 8 overview: how the LibraryApi files connect

Project: [`week2-webapi/day08/LibraryApi`](../week2-webapi/day08/LibraryApi). ASP.NET Core Web API + EF Core 10 + SQL Server.

## 1. The big picture

```
                 HTTP request: GET /api/books/3
                              │
┌─────────────────────────────▼─────────────────────────────┐
│ Program.cs: startup. Registers everything in DI, builds    │
│ the pipeline. Reads appsettings + User Secrets.            │
└─────────────────────────────┬─────────────────────────────┘
                              │ DI creates a SCOPE for this request
                              ▼
  Controllers/BooksController      HTTP layer: route, read input, pick status code
                              │ uses IBookService
                              ▼
  Services/BookService             business rules: paging limits, trim, "on loan → 409", logging
                              │ uses IRepository<Book>        (+ IOptions<LibraryOptions>, ILogger)
                              ▼
  Repositories/EfRepository<T>     data access: LINQ queries, SaveChanges
                              │ uses LibraryDbContext
                              ▼
  Data/LibraryDbContext            EF session: DbSets, change tracking
                              │ model from: Models/* + Data/Configurations/*
                              ▼
                     SQL Server (Docker)  ← schema created by Data/Migrations/*
                              │
            Book object ◄─────┘ ... back up the chain → JSON → 200 OK
```

**The rule:** each layer only talks to the one below it, and through an interface (`IBookService`, `IRepository<T>`). That's why swapping the in-memory repository (Day 7) for EF Core (Day 8) took one line in `Program.cs`.

**NestJS mapping:** Controller → Service → Repository is `@Controller` → `@Injectable()` service → `@InjectRepository()`. `Program.cs` is `main.ts` + `AppModule`.

## 2. Every file in one line

### Startup and settings

| File | What it does |
| --- | --- |
| `Program.cs` | Entry point. Registers services in DI (`AddDbContext`, `AddScoped`, `Configure<LibraryOptions>`), turns on Swagger, maps controllers, runs the app. |
| `appsettings.json` | Base settings for all environments: log levels, the `Library` section (page sizes). |
| `appsettings.Development.json` | Overrides for local development: debug logs, SQL logging, page size 2. |
| User Secrets *(outside the repo)* | Secrets: the connection string with the password, the API key. |
| `Properties/launchSettings.json` | How `dotnet run`/`watch` starts locally: port 5071, `ASPNETCORE_ENVIRONMENT=Development`. |
| `LibraryApi.csproj` | Project file: .NET 10, NuGet packages (EF Core, SqlServer, OpenApi, Swagger UI), UserSecretsId. |
| `Options/LibraryOptions.cs` | A typed class for the `"Library"` config section, injected as `IOptions<LibraryOptions>`. |

### HTTP layer

| File | What it does |
| --- | --- |
| `Controllers/BooksController.cs` | Endpoints for `/api/books` (GET, GET by id, POST, PUT, DELETE). Translates service results into status codes (200/201/204/404/409). No business logic. |

### Business layer

| File | What it does |
| --- | --- |
| `Services/IBookService.cs` | The contract (interface): what the service can do. The controller depends on this. |
| `Services/BookService.cs` | The rules: clamps paging with config, trims text, ignores client Ids, blocks deleting books on loan, logs. Knows nothing about HTTP or SQL. |
| `Services/DeleteBookResult.cs` | An enum `Deleted / NotFound / OnLoan`: the service's answer, which the controller maps to 204/404/409. |

### Data access layer

| File | What it does |
| --- | --- |
| `Repositories/IRepository.cs` | The generic contract: `GetPageAsync`, `GetByIdAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`. |
| `Repositories/EfRepository.cs` | The EF Core implementation: turns those calls into LINQ + `SaveChangesAsync`. Works for any `T : IEntity`. |

### EF Core: the database layer

| File | What it does |
| --- | --- |
| `Data/LibraryDbContext.cs` | The session with the database: one `DbSet` per table, and `OnModelCreating` loads all configurations. |
| `Data/Configurations/BookConfiguration.cs` | How `Book` maps to SQL: max lengths, Author index, Year CHECK, seed books. |
| `Data/Configurations/MemberConfiguration.cs` | Member mapping: lengths, unique email, seed members. |
| `Data/Configurations/LoanConfiguration.cs` | The relationships Loan → Member (Cascade) and Loan → Book (Restrict), seed loans. |
| `Data/Configurations/GenreConfiguration.cs` | Genre mapping, unique name, many-to-many with Book (`BookGenres`), seed genres and links. |
| `Data/Migrations/…_<Name>.cs` | One schema change each, with `Up()` (apply) and `Down()` (undo). Run by `dotnet ef database update`. |
| `Data/Migrations/…_<Name>.Designer.cs` | Auto-generated metadata for that migration. Don't edit. |
| `Data/Migrations/LibraryDbContextModelSnapshot.cs` | The last known model. `migrations add` compares against it. Don't edit. |

The migrations, in order:

| Migration | What it did |
| --- | --- |
| `InitialCreate` | Created `Books` with the conventions (`nvarchar(max)`). |
| `ConfigureBook` | Title 200 / Author 150, Author index, Year CHECK. |
| `AddMembersLoansGenres` | `Members`, `Loans`, `Genres`, `BookGenres` + foreign keys. |
| `SeedData` | Inserted books, members, genres, book ↔ genre links, loans. |

### Models: entities

| File | What it does |
| --- | --- |
| `Models/IEntity.cs` | "Anything with an `Id`". Lets the generic repository work with any entity. |
| `Models/Book.cs` | Entity → `Books` table. Columns + navigations `Loans` and `Genres`. |
| `Models/Member.cs` | Entity → `Members`. Navigation `Loans`. |
| `Models/Loan.cs` | Entity → `Loans`. Foreign keys `BookId`, `MemberId` + their navigations. |
| `Models/Genre.cs` | Entity → `Genres`. Navigation `Books` (many-to-many). |
| `Models/PagedResult.cs` | Not an entity (no table). A response wrapper: `Items`, `Page`, `PageSize`, `TotalCount`, `TotalPages`. |

### Testing

| File | What it does |
| --- | --- |
| `LibraryApi.http` | Every request with its expected status, including 3 known 500s. |

## 3. DTOs: where are they?

There are no DTOs yet. Right now the entity `Book` does three jobs:

```
POST body (JSON) ──► Book ──► database row ──► Book ──► response (JSON)
   input shape       entity     table           entity    output shape
```

That causes the known gaps: no validation (500 instead of 400), clients can send `id`/`loans`, and responses show `"loans": []`.

The planned flow:

```
CreateBookRequest (DTO in) ──► Book (entity) ──► database ──► Book ──► BookResponse (DTO out)
   validation rules               only the service/repo use it              only what the client should see
```

Entity = database shape. DTO = API shape. (In NestJS: `CreateBookDto` with `class-validator` vs the TypeORM `@Entity`.) `PagedResult<T>` is already a small DTO: it shapes the response but isn't stored.

## 4. Two flows to remember

**A. When you run `dotnet ef ...` (design time):**

```
Models/*.cs + Data/Configurations/*.cs ─► LibraryDbContext.OnModelCreating ─► "current model"
      compare with LibraryDbContextModelSnapshot.cs ─► new Data/Migrations/…_X.cs
database update ─► runs pending Up()s ─► SQL Server ─► __EFMigrationsHistory
```

**B. When a request arrives (runtime):**

```
Request ─► scope ─► BooksController ─► BookService ─► EfRepository ─► LibraryDbContext ─► SQL
         (one DbContext per request, disposed at the end)
```

Migrations never run during a request; they only change the schema.

## 5. The DI registrations that wire it all (`Program.cs`)

```csharp
AddControllers()                                   // finds BooksController
AddDbContext<LibraryDbContext>(UseSqlServer(...))  // Scoped
AddScoped<IRepository<Book>, EfRepository<Book>>() // Scoped (holds the DbContext)
AddScoped<IBookService, BookService>()             // Scoped
Configure<LibraryOptions>(GetSection("Library"))   // IOptions<LibraryOptions>
// ILogger<T> is registered automatically
```

**Who asks for what:** the controller asks for `IBookService` → DI creates `BookService`, which asks for `IRepository<Book>` → DI creates `EfRepository<Book>`, which asks for `LibraryDbContext` → DI creates it with the SQL Server options. Nobody uses `new`; DI builds the whole chain for each request.

## 6. Quick reference

### EF Core CLI

```bash
dotnet tool restore                                  # install the pinned dotnet-ef
dotnet ef migrations add <Name> --output-dir Data/Migrations
dotnet ef migrations list                            # which are applied / pending
dotnet ef migrations remove                          # delete the LAST, unapplied migration
dotnet ef database update                            # apply pending migrations
dotnet ef database update <Name>                     # go to that migration (runs Down when going back)
dotnet ef database drop -f                           # delete the database (local only!)
dotnet ef migrations script --idempotent -o migrate.sql   # SQL for pipelines
dotnet ef migrations bundle -o efbundle              # executable alternative
```

### NestJS + TypeORM → .NET + EF Core

| NestJS / TypeORM | .NET / EF Core |
| --- | --- |
| `DataSource` / `EntityManager` | `LibraryDbContext` |
| `Repository<Book>` | `DbSet<Book>` |
| `@Entity()`, `@Column({ length })` | plain class + `IEntityTypeConfiguration<T>` (or annotations) |
| `@ManyToOne` / `@OneToMany` | `HasOne().WithMany().HasForeignKey()` |
| `@ManyToMany` + `@JoinTable` | `HasMany().WithMany().UsingEntity("BookGenres")` |
| `repo.save()` (saves immediately) | `Add()` ... `SaveChangesAsync()` (unit of work) |
| `find({ relations: [...] })` | `.Include(...)` (Day 9) |
| `migration:generate` / `migration:run` / `migration:revert` | `migrations add` / `database update` / `database update <Previous>` |
| `migrations` table | `__EFMigrationsHistory` |
| `logging: true` | log category `Microsoft.EntityFrameworkCore.Database.Command` |
| `.env` + `ConfigService` | User Secrets + `GetConnectionString` |

### Known gaps (for the next days)

1. No input validation: bad years or long titles reach the database → 500. Fix: DTOs + validation → 400.
2. Deleting a book with loan history → 500. Fix: a business rule → 409.
3. Entities are returned directly (`"loans": []`, `"genres": []`). Fix: response DTOs.
4. Navigations aren't loaded yet. Next: `Include`, projections with `Select`, filtering, N+1 (Day 9).

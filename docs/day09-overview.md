# Day 9 overview: querying well

Project: [`week2-webapi/day09/LibraryApi`](../week2-webapi/day09/LibraryApi). Built on Day 8 ([overview](day08-overview.md)): same database model, plus DTOs, query classes, transactions and a raw SQL report.

## 1. The big picture: reads and writes take different paths

```
READS  (fetch + shape → DTOs, never tracked)
  BooksController   → BookService → IRepository<Book>   ┐  simple, one table
  BooksController   → BookQueries   (details, N+1 demo)  │
  MembersController → MemberQueries (a member's loans)   ├─► LibraryDbContext ─► SQL Server
  LoansController   → LoanQueries   (search, by id)      │
  ReportsController → ReportQueries (raw SQL report)     │
WRITES (rules + transactions → tracked entities)        │
  BooksController   → BookService → IRepository<Book/Loan>
  LoansController   → LoanService   (borrow / return) ───┘
```

**Why query classes skip `IRepository<T>`:** the generic repository only knows "one table, one `T`". Reads that join other tables, or need a special shape, use the `DbContext` directly. Writes with business rules still go through a service. (NestJS: a reports service using `createQueryBuilder()` next to the normal repository.)

## 2. New and changed files

### DTOs (`Dtos/`)

| File | What it does |
| --- | --- |
| `BookResponse.cs` | Response for one book. Holds `Projection` (an `Expression`, translated to SQL) and `FromEntity` (C# mapping). |
| `BookDetailsResponse.cs` | A book + genre names + its loans (`BookLoanResponse`), flattened. |
| `BookWithGenresResponse.cs` | One row of the book list with genre names (the N+1 demo). |
| `MemberLoansResponse.cs` | A member + their loans (`MemberLoanResponse`), with a calculated `Status`. |
| `LoanSearchParameters.cs` | Every query-string parameter of `GET /api/loans` in one class, plus the enums `LoanSortBy` and `SortDirection`. |
| `LoanListItemResponse.cs` | One loan row + `Projection(now)`: a projection that needs a parameter. |
| `BorrowBookRequest.cs` | The first **request** DTO: `{ bookId, memberId }`. |
| `MostBorrowedBookRow.cs` | One row of the raw SQL report. Filled by column name. |

### Query classes (`Queries/`): read-only, `DbContext` + projections

| File | What it does |
| --- | --- |
| `BookQueries.cs` | `GetDetailsAsync` two ways (`Select` vs `Include`), and `GetAllWithGenresAsync` (N+1 vs fixed). |
| `MemberQueries.cs` | `GetLoansAsync`: Members → Loans → Books in one query; status via `CASE WHEN`. |
| `LoanQueries.cs` | `SearchAsync`: builds an `IQueryable` step by step (filters, count, sort + Id tie-breaker, page). `GetByIdAsync`. |
| `ReportQueries.cs` | `GetMostBorrowedAsync`: `Database.SqlQuery<T>($"...")` with a CTE and `RANK() OVER`. |

### Controllers

| File | Endpoints |
| --- | --- |
| `BooksController.cs` | + `GET /api/books/{id}/details?strategy=`, `GET /api/books/with-genres?naive=`. Reads return `BookResponse`. |
| `MembersController.cs` | **new**: `GET /api/members/{id}/loans` |
| `LoansController.cs` | **new**: `GET /api/loans`, `GET /api/loans/{id}`, `POST /api/loans` (borrow), `POST /api/loans/{id}/return` |
| `ReportsController.cs` | **new**: `GET /api/reports/most-borrowed?top=&from=&to=` |

### Services, repository, models, data

| File | What changed |
| --- | --- |
| `Services/LoanService.cs` + `ILoanService.cs` | **new**: borrow (explicit transaction + `ExecuteUpdateAsync`) and return (one `SaveChanges`). |
| `Services/LoanResults.cs` | **new**: `BorrowStatus`, `BorrowResult`, `ReturnStatus`. |
| `Services/BookService.cs` | Reads return DTOs. Delete checks loan history → `HasLoanHistory` (409, was 500). |
| `Repositories/IRepository.cs` + `EfRepository.cs` | Read methods take a `selector` (projection). New `AnyAsync`. |
| `Models/LoanStatus.cs` | **new**: `Open / Returned / Overdue`. Calculated, never stored. |
| `Data/Configurations/LoanConfiguration.cs` | Index on `ReturnedAt` replaced by the filtered index `IX_Loans_DueAt_NotReturned`. |
| `Data/Migrations/…_AddLoansDueAtNotReturnedIndex.cs` | **new** migration for that index. |
| `Options/LibraryOptions.cs` | + `LoanDays` (14). |
| `Program.cs` | Enums as text in JSON, `TimeProvider`, open generic `IRepository<>`, the query classes and `ILoanService`. |
| `LibraryApi.http` | All Day 9 requests (35 with an expected status); `# @name borrow` reuses the new loan's Id. |

## 3. The ideas, one line each

| Idea | Remember |
| --- | --- |
| **DTO** | Entity = database shape, DTO = API shape. GET returns DTOs. |
| **Projection** | `.Select(...)` = choose the columns and the shape. Runs in SQL, nothing tracked. |
| **`Expression` vs `Func`** | An `Expression` is a description EF can turn into SQL; a `Func` is compiled C#. |
| **`Include` / `ThenInclude`** | Load whole related entities. Use it when you will **change** them. |
| **`Select` with navigations** | `l.Book.Title` inside `Select` → EF writes the JOIN (it knows the link from `HasOne(...).HasForeignKey(...)`). |
| **N+1** | A query inside a loop. In the log: the same SQL repeated with different parameters. |
| **Cartesian explosion** | Two collections in one query multiply rows. `AsSplitQuery()` when they are large. |
| **`IQueryable`** | A query description. Nothing runs until `ToListAsync` / `FirstOrDefaultAsync` / `CountAsync`. |
| **Stable paging** | Always end the sort with a unique column (`ThenBy(l => l.Id)`). |
| **Index** | For frequent searches that find few rows in a big table. Measure: Scan → Seek. |
| **Filtered index** | Only some rows (`WHERE ReturnedAt IS NULL`). Include the filter column, or SQL Server does lookups. |
| **`TagWith`** | Puts `-- name` on top of the SQL so you can find it in logs. |
| **Transaction** | All or nothing. One `SaveChanges` = one transaction. Several steps → `BeginTransactionAsync` + `CommitAsync`. |
| **Race conditions** | Check and change in ONE `UPDATE ... WHERE IsAvailable = 1`, then look at the rows affected. |
| **`TimeProvider`** | Inject the clock instead of `DateTime.UtcNow`, so tests can fake "now". |
| **Raw SQL** | `SqlQuery<T>($"...{value}")` / `FromSql`: values become parameters. Never `+` user input into SQL. |

## 4. Quick reference

```csharp
// Read with a projection (no tracking, only needed columns)
_db.Books.Where(b => b.Id == id).Select(b => new BookResponse(...)).FirstOrDefaultAsync(ct);

// Load to change, then save (one SaveChanges = one transaction)
var loan = await _db.Loans.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == id, ct);
loan.ReturnedAt = now; loan.Book.IsAvailable = true;
await _db.SaveChangesAsync(ct);

// Explicit transaction + atomic "check and change"
await using var tx = await _db.Database.BeginTransactionAsync(ct);
int claimed = await _db.Books.Where(b => b.Id == id && b.IsAvailable)
    .ExecuteUpdateAsync(s => s.SetProperty(b => b.IsAvailable, false), ct);
if (claimed == 0) return Conflict;           // leaving without Commit → rollback
_db.Loans.Add(loan); await _db.SaveChangesAsync(ct);
await tx.CommitAsync(ct);

// Raw SQL, safely parameterized
_db.Database.SqlQuery<MyRow>($"SELECT ... WHERE LoanedAt >= {from}").ToListAsync(ct);
```

### NestJS + TypeORM → .NET + EF Core (new today)

| NestJS / TypeORM | .NET / EF Core |
| --- | --- |
| `find({ relations: { loans: { member: true } } })` | `.Include(b => b.Loans).ThenInclude(l => l.Member)` |
| `qb.select([...])` | `.Select(b => new Dto(...))` |
| `qb.andWhere(...)` when a filter is present | `if (x is not null) query = query.Where(...)` |
| `@Query() dto: SearchDto` | `[FromQuery] LoanSearchParameters search` |
| `dataSource.transaction(async m => ...)` | `BeginTransactionAsync` ... `CommitAsync` |
| `repo.update({ id, isAvailable: true }, {...})` → `affected` | `ExecuteUpdateAsync(...)` → rows affected |
| `dataSource.query('... $1', [x])` | `Database.SqlQuery<T>($"... {x}")` |

## 5. Known gaps (Day 10)

1. No input validation: `year: 3000` or a 201-character title → 500. Fix: validation → 400.
2. `POST`/`PUT /api/books` take the `Book` entity, so the client can send `isAvailable` and "free" a borrowed book. Fix: request DTOs.
3. Error bodies are plain strings. Fix: `ProblemDetails` + global error handling.

# Day 10 overview: validation and error handling

Project: [`week2-webapi/day10/LibraryApi`](../week2-webapi/day10/LibraryApi). Built on Day 9 ([overview](day09-overview.md)). Same database model and no new migrations. The goal: a wrong request gets a **clear 4xx in one format** (ProblemDetails). It never gets a 500 or a stack trace.

## 1. The big picture: where each error is handled

```
Request
  │
  ├─ 1. VALIDATION (at the door, before the action runs)     → 400 ValidationProblemDetails
  │     one field:   [Required] [StringLength] [Range] [EmailAddress]
  │     two fields:  IValidatableObject.Validate (from ≤ to)
  │
  ├─ 2. SERVICE RESULT (business rules, needs the database)  → Problem(404 / 409)
  │     BookNotFound, BookNotAvailable, EmailTaken, Overdue...
  │
  ├─ 3. DATABASE RULE (a race: unique index, FK, CHECK)      → DatabaseExceptionHandler → 409
  │
  └─ 4. ANYTHING ELSE (a bug, the database is down)          → GlobalExceptionHandler → 500
                                                               (log everything, send little)

Every error → ONE format: application/problem+json { type, title, status, detail, instance, traceId }
```

## 2. New and changed files

### Request DTOs and validation (`Dtos/`)

| File | What it does |
| --- | --- |
| `CreateBookRequest.cs` | **new**: `(Title, Author, Year)` + `ToEntity()`. It has no `Id` and no `IsAvailable`. Rules: `[Required]`, `[StringLength(200/150)]`, `[Range(1450, 2100)]` (the same limits as the database). |
| `UpdateBookRequest.cs` | **new**: the same fields + `ApplyTo(book)`. It only copies the 3 editable fields. A PUT can't "free" a borrowed book any more. |
| `BorrowBookRequest.cs` | + `[Range(1, int.MaxValue)]` on both Ids (a missing int arrives as `0`). |
| `LoanSearchParameters.cs` | + `IValidatableObject`: `from ≤ to`, and `[Range]` on `Page`. |
| `MostBorrowedParameters.cs` | **new**: `top` (1–50), `from` and `to` for the report, validated in the same way. |
| `CreateMemberRequest.cs` / `MemberResponse.cs` | **new**: `(Name, Email)` with `[EmailAddress]` and `NormalizedEmail` (trimmed, lower-case). |
| `RenewLoanRequest.cs` | **new** (the Step 9 exercise): `Days`, `[Range(1, 14)]`. |

### Error handling (`ErrorHandling/` + `Program.cs`)

| File | What it does |
| --- | --- |
| `ErrorHandling/GlobalExceptionHandler.cs` | **new**: `IExceptionHandler`, the catch-all. It logs the full exception with the traceId and sends a 500 ProblemDetails. The exception message is included only in Development. |
| `ErrorHandling/DatabaseExceptionHandler.cs` | **new**: a `DbUpdateException` with SQL error 2601/2627 (duplicate) or 547 (FK/CHECK) becomes a **409**. Anything else returns `false`. |
| `Program.cs` | `AddProblemDetails` (+ `instance` on every error), `AddExceptionHandler` × 2 (specific first), `UseExceptionHandler()` first in the pipeline, `UseStatusCodePages()`, `LowercaseUrls`, `IMemberService`. |

### Controllers and services

| File | What changed |
| --- | --- |
| `Controllers/*.cs` | Every error is `Problem(statusCode, title, detail)`, never `NotFound("text")`. `[ProducesResponseType]` on every action, and 500 on the class. No manual `from > to` checks. |
| `Controllers/MembersController.cs` | + `GET /api/members/{id}` and `POST /api/members` (201, or 409 "Email already in use"). |
| `Controllers/LoansController.cs` | + `POST /api/loans/{id}/renew` (200/400/404/409). |
| `Controllers/ReportsController.cs` | Binds `[FromQuery] MostBorrowedParameters`. `top=100` is a 400 (it used to be silently capped). |
| `Controllers/DebugController.cs` | **new, learning only**: `GET /api/debug/throw` (Development only, hidden from Swagger). |
| `Services/BookService.cs` | Takes the request DTOs. Update = **load → change 3 fields → save**. |
| `Services/MemberService.cs` + `IMemberService.cs` + `MemberResults.cs` | **new**: create with an email check (the unique index is the real lock). |
| `Services/LoanService.cs` + `LoanResults.cs` | + `RenewAsync` / `RenewStatus` (exists → not returned → not overdue → `DueAt += days`). |
| `LibraryApi.http` | Day 10 section + updated expectations: **57 requests, all match**. |

## 3. The ideas, one line each

| Idea | Remember |
| --- | --- |
| **Request DTO** | Only the fields the client **may** set. Unknown JSON fields are ignored. |
| **Server-owned fields** | `Id`, `IsAvailable` and dates are never in a request. The code that owns the rule sets them. |
| **Data annotations** | Rules on the DTO. `[ApiController]` checks them and returns 400 before the action runs. |
| **`int` + `[Required]`** | Does nothing: a missing int is `0`. Use `[Range(1, ...)]`. |
| **Records** | Put the attributes on the constructor **parameters**, not `[property: ...]`. |
| **`IValidatableObject`** | Rules that need two fields. They run only after the attributes pass. |
| **Validation vs business rules** | "Is the request well-formed?" → 400. "Can it happen **now**?" → the service → 404/409. |
| **ProblemDetails** | `title` = the kind of error (stable), `detail` = this case, `traceId` = find it in the logs. |
| **`Problem(...)`** | Only for errors. Success is `Ok` / `CreatedAtAction` / `NoContent`. |
| **`IExceptionHandler`** | The safety net. Several handlers run in registration order; return `false` = "not mine". |
| **SQL error numbers** | 2601/2627 = the value already exists (unique), 547 = FK/CHECK. Look in `DbUpdateException.InnerException`. |
| **Check + unique index** | The check gives a friendly 409. The index is the real lock against races. |
| **`[ProducesResponseType]`** | Documents the contract in OpenAPI. It changes nothing at runtime. |
| **400 vs 422** | We use 400 (the ASP.NET Core default). Pick one rule and use it everywhere. |

## 4. Quick reference

```csharp
// Request DTO with rules (record → attributes on the parameters)
public record CreateBookRequest(
    [Required, StringLength(200)] string Title,
    [Range(1450, 2100)] int Year);

// Cross-field rule
public class Search : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (From > To) yield return new ValidationResult("'to' must be on or after 'from'.", [nameof(To)]);
    }
}

// An error from a controller
return Problem(statusCode: StatusCodes.Status409Conflict, title: "Book not available", detail: $"Book {id} is already on loan.");

// Program.cs
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = c => c.ProblemDetails.Instance = ...);
builder.Services.AddExceptionHandler<DatabaseExceptionHandler>();   // specific first
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();     // catch-all last
app.UseExceptionHandler();                                          // first in the pipeline
app.UseStatusCodePages();                                           // empty 404/405 → ProblemDetails

// The documented contract
[ProducesResponseType<BookResponse>(StatusCodes.Status201Created)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
```

### NestJS → .NET (new today)

| NestJS | .NET |
| --- | --- |
| `class-validator` (`@IsNotEmpty`, `@MaxLength`, `@Min/@Max`) | `[Required]`, `[StringLength]`, `[Range]` |
| `ValidationPipe({ whitelist: true })` | `[ApiController]` + request DTOs |
| `throw new ConflictException('...')` | a service result → `return Problem(statusCode: 409, ...)` |
| a global `@Catch()` ExceptionFilter | `IExceptionHandler` + `app.UseExceptionHandler()` |
| `@ApiResponse({ status: 409 })` | `[ProducesResponseType<ProblemDetails>(409)]` |
| Postgres `23505` (unique) | SQL Server `2601` / `2627` |

## 5. Before / after

| Situation | Day 9 | Day 10 |
| --- | --- | --- |
| `year: 3000` | 500 + stack trace | 400 `errors.Year` |
| empty title | 201 (junk saved) | 400 `errors.Title` |
| PUT `isAvailable: true` on a borrowed book | the book was "freed" | ignored |
| borrow a book that's on loan | 409 text/plain | 409 ProblemDetails |
| unknown URL / wrong method | empty body | ProblemDetails |
| bug or database down | 500 + stack trace, SQL, paths | 500 ProblemDetails, details only in the log |
| duplicate email at the same moment | 500 | 409 "Duplicate value" |
| Swagger | "200" for everything | the real 200/201/204/400/404/409/500 |

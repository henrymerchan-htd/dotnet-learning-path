using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Library.Api.ErrorHandling;

// Day 10 Step 7: some database errors are NOT bugs: the database refused the change because
// of one of its RULES (unique index, foreign key, check constraint). That's a 409 Conflict
// ("your request conflicts with the current data"), not a 500.
//
// It runs BEFORE GlobalExceptionHandler (order of AddExceptionHandler in Program.cs):
//   DbUpdateException with a known SQL error number → this handler → 409, return true
//   anything else                                    → return false → GlobalExceptionHandler → 500
public sealed class DatabaseExceptionHandler : IExceptionHandler
{
    // SQL Server error numbers (SqlException.Number):
    private const int UniqueIndexViolation = 2601;   // duplicate key in a UNIQUE INDEX
    private const int UniqueConstraintViolation = 2627; // duplicate key in a UNIQUE CONSTRAINT / primary key
    private const int ConstraintViolation = 547;    // FOREIGN KEY or CHECK constraint

    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<DatabaseExceptionHandler> _logger;

    public DatabaseExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<DatabaseExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // EF wraps the real SQL error: DbUpdateException → InnerException = SqlException.
        // "is ... and ..." = a type check + a variable in one go (pattern matching).
        if (exception is not DbUpdateException { InnerException: SqlException sqlException })
        {
            return false;   // not a database rule → let the next handler deal with it
        }

        (string title, string detail)? problem = sqlException.Number switch
        {
            UniqueIndexViolation or UniqueConstraintViolation =>
                ("Duplicate value", "A record with the same unique value already exists."),
            ConstraintViolation =>
                ("Constraint violation", "The change conflicts with related data."),
            _ => null
        };

        if (problem is null)
        {
            return false;   // another SQL error (timeout, login...) → a real 500
        }

        // Warning, not Error: the system works fine, the request just conflicted with the data.
        // The SQL message (index names, values) goes to the LOG only, never to the client.
        _logger.LogWarning(exception, "Database rule {SqlErrorNumber} rejected {Method} {Path}",
            sqlException.Number, httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = problem.Value.title,
                Detail = problem.Value.detail
            },
            Exception = exception
        });
    }
}

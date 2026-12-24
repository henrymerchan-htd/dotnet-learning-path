using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.ErrorHandling;

// Day 10 Step 6: the LAST safety net. Any exception nobody caught (a bug, the database is down,
// a timeout...) ends up here instead of crashing the request with a stack trace.
//
// Flow:  request → app.UseExceptionHandler() → controllers ... 💥 throw
//                         ↑ catches it, calls TryHandleAsync below, sends OUR response.
//
// Rules of a good handler:
//   1. LOG everything (full exception + stack trace) → for us, in the server logs.
//   2. SEND little → for the client: a 500 ProblemDetails, NO stack trace, NO SQL, NO file paths.
//   3. The traceId links both: the client reports it, we search the logs for it.
//
// NestJS equivalent: a global @Catch() ExceptionFilter.
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        IHostEnvironment environment,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _environment = environment;
        _logger = logger;
    }

    // Return true  = "I handled it, the response is written."
    // Return false = "not mine", the next handler (or the default behaviour) takes over.
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // 1. LOG: the exception object goes in FIRST, so the logger prints the full stack trace.
        // The traceId is the SAME value the client gets in the ProblemDetails "traceId".
        string traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        _logger.LogError(exception, "Unhandled exception for {Method} {Path} (traceId {TraceId})",
            httpContext.Request.Method, httpContext.Request.Path, traceId);

        // 2. SEND: a generic 500. Never exception.ToString() or exception.StackTrace to the client.
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred",
            // Development: show the message to help YOU debug. Production: say nothing specific.
            Detail = _environment.IsDevelopment()
                ? $"{exception.GetType().Name}: {exception.Message}"
                : "Please try again later. If it keeps happening, contact support with the traceId."
        };

        // IProblemDetailsService (from AddProblemDetails) writes it as application/problem+json,
        // runs CustomizeProblemDetails (adds "instance") and adds "traceId".
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}

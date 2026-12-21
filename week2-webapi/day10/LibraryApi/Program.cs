// =====================================================================
//  Day 10: validation and error handling (built on Day 9)
//  Layers:  BooksController (HTTP) → IBookService (rules) → IRepository<Book> (storage)
//  Run: dotnet watch   → http://localhost:5071/swagger
// =====================================================================

using LibraryApi.Data;
using LibraryApi.ErrorHandling;
using LibraryApi.Models;
using LibraryApi.Options;
using LibraryApi.Queries;
using LibraryApi.Repositories;
using LibraryApi.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

// Reads appsettings.json → appsettings.{Environment}.json → User Secrets (Development)
// → environment variables → command line. Later sources win.
var builder = WebApplication.CreateBuilder(args);

// JsonStringEnumConverter: enums go to JSON as TEXT ("Overdue") instead of numbers (2).
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

// Day 10 Step 8: lowercase URLs in generated links, e.g. Location: /api/members/3 (not /api/Members/3).
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// Day 10 Step 5: PROBLEM DETAILS (RFC 9457) as the ONE error format of the whole API.
// AddProblemDetails registers the service that writes errors as application/problem+json,
// also for errors that never reach a controller (unknown route, 405, exceptions in Step 6).
// CustomizeProblemDetails runs for EVERY ProblemDetails (controllers included) just before
// it is written: a good place for fields every error should have.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        // "instance" = which request failed, e.g. "POST /api/loans".
        context.ProblemDetails.Instance =
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
    };
});

// Day 10 Step 6: the global exception handler (ErrorHandling/GlobalExceptionHandler.cs).
// Registered as a service here; switched ON in the pipeline with app.UseExceptionHandler().
// You can register several; they run in this order until one returns true.
// Day 10 Step 7: the SPECIFIC handler first (database rules → 409), the catch-all last (→ 500).
builder.Services.AddExceptionHandler<DatabaseExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// DATABASE (EF Core + SQL Server)
// The connection string lives in User Secrets ("ConnectionStrings:Library"), never in appsettings.json.
// GetConnectionString("Library") is a shortcut for Configuration["ConnectionStrings:Library"].
string connectionString = builder.Configuration.GetConnectionString("Library")
    ?? throw new InvalidOperationException("Connection string 'Library' is missing. Set it with dotnet user-secrets.");

// AddDbContext registers LibraryDbContext as SCOPED: one context per HTTP request.
builder.Services.AddDbContext<LibraryDbContext>(options =>
{
    options.UseSqlServer(connectionString);

    // Development only: show the real parameter VALUES in the SQL log (e.g. @id='3')
    // and more detailed error messages. Never in production: values can be personal data.
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});

// LIFETIMES
// Scoped: the EF repository holds a DbContext (Scoped), so it must be Scoped too.
// Day 9 Step 8: OPEN GENERIC registration. One line covers IRepository<Book>, IRepository<Loan>,
// IRepository<Member>...: when a class asks for IRepository<X>, DI creates EfRepository<X>.
builder.Services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
// Scoped: one BookService per HTTP request (the usual choice for business services).
builder.Services.AddScoped<IBookService, BookService>();
// Day 9 Step 8: borrowing and returning (writes that touch TWO tables → transactions).
builder.Services.AddScoped<ILoanService, LoanService>();
// Day 10 Step 7: creating members (unique email rule).
builder.Services.AddScoped<IMemberService, MemberService>();
// Day 9: read-only query classes (related data, projections). Scoped: they hold the DbContext.
// Registered as the class itself (no interface): fine for simple read helpers.
builder.Services.AddScoped<BookQueries>();
builder.Services.AddScoped<MemberQueries>();
builder.Services.AddScoped<LoanQueries>();
builder.Services.AddScoped<ReportQueries>();

// The clock. Singleton: the system clock has no state, one instance is enough.
// Classes ask for TimeProvider instead of calling DateTime.UtcNow, so tests can fake the time.
builder.Services.AddSingleton(TimeProvider.System);

// OPTIONS PATTERN: fill a LibraryOptions object from the "Library" section of configuration,
// so classes can inject IOptions<LibraryOptions> instead of reading string keys.
builder.Services.Configure<LibraryOptions>(
    builder.Configuration.GetSection(LibraryOptions.SectionName));

var app = builder.Build();

// Day 10 Step 6: FIRST in the pipeline, so it wraps everything after it: any exception
// thrown later (controllers, services, EF) comes back up here and is turned into a
// 500 ProblemDetails by GlobalExceptionHandler. Replaces the Development stack-trace page.
app.UseExceptionHandler();

// SEED DATA: no code here anymore. Since Day 8 Step 8 the seed lives in the entity
// configurations (HasData) and is inserted by the migrations (dotnet ef database update).

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "LibraryApi v1");
    });
}

// Day 10 Step 5: an EMPTY error response (e.g. 404 for /api/nothing, 405 wrong method)
// gets a ProblemDetails body instead of nothing. Uses the service from AddProblemDetails.
app.UseStatusCodePages();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

await app.RunAsync();

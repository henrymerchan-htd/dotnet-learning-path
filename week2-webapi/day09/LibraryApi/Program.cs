// =====================================================================
//  Day 9: querying well (built on Day 8: EF Core + SQL Server)
//  Layers:  BooksController (HTTP) → IBookService (rules) → IRepository<Book> (storage)
//  Run: dotnet watch   → http://localhost:5071/swagger
// =====================================================================

using LibraryApi.Data;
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

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

await app.RunAsync();

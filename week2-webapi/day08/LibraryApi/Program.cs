// =====================================================================
//  Day 8: EF Core + SQL Server (built on Day 7: DI, configuration, options, logging)
//  Layers:  BooksController (HTTP) → IBookService (rules) → IRepository<Book> (storage)
//  Run: dotnet watch   → http://localhost:5071/swagger
// =====================================================================

using LibraryApi.Data;
using LibraryApi.Models;
using LibraryApi.Options;
using LibraryApi.Repositories;
using LibraryApi.Services;
using Microsoft.EntityFrameworkCore;

// Reads appsettings.json → appsettings.{Environment}.json → User Secrets (Development)
// → environment variables → command line. Later sources win.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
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
// Day 7 used AddSingleton<IRepository<Book>, InMemoryRepository<Book>>(). Only this line changed:
// the service and the controller depend on IRepository<Book>, so they didn't need to know.
builder.Services.AddScoped<IRepository<Book>, EfRepository<Book>>();
// Scoped: one BookService per HTTP request (the usual choice for business services).
builder.Services.AddScoped<IBookService, BookService>();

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

// =====================================================================
//  Day 7: dependency injection, configuration, options, logging
//  Layers:  BooksController (HTTP) → IBookService (rules) → IRepository<Book> (storage)
//  Run: dotnet watch   → http://localhost:5071/swagger
// =====================================================================

using LibraryApi.Models;
using LibraryApi.Options;
using LibraryApi.Repositories;
using LibraryApi.Services;

// Reads appsettings.json → appsettings.{Environment}.json → User Secrets (Development)
// → environment variables → command line. Later sources win.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// LIFETIMES
// Singleton: one repository for the whole app (the in-memory data must survive between requests).
builder.Services.AddSingleton<IRepository<Book>, InMemoryRepository<Book>>();
// Scoped: one BookService per HTTP request (the usual choice for business services).
builder.Services.AddScoped<IBookService, BookService>();

// OPTIONS PATTERN: fill a LibraryOptions object from the "Library" section of configuration,
// so classes can inject IOptions<LibraryOptions> instead of reading string keys.
builder.Services.Configure<LibraryOptions>(
    builder.Configuration.GetSection(LibraryOptions.SectionName));

var app = builder.Build();

// Seed data (ids 1, 2, 3). Book 3 is on loan, so DELETE /api/books/3 returns 409.
var bookRepository = app.Services.GetRequiredService<IRepository<Book>>();
bookRepository.Add(new Book { Title = "Clean Code", Author = "Robert C. Martin", Year = 2008 });
bookRepository.Add(new Book { Title = "The Pragmatic Programmer", Author = "Andrew Hunt, David Thomas", Year = 1999 });
bookRepository.Add(new Book { Title = "Domain-Driven Design", Author = "Eric Evans", Year = 2003, IsAvailable = false });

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

app.Run();

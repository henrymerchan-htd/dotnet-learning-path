// =====================================================================
//  Day 6: a controller-based Web API (CRUD for /api/books)
//  Program.cs always follows: builder → services → Build() → middleware → Run()
//  Run: dotnet watch   → http://localhost:5071/swagger
// =====================================================================

using LibraryApi.Models;
using LibraryApi.Repositories;

// 1. BUILDER: loads appsettings.json, logging, environment...
var builder = WebApplication.CreateBuilder(args);

// 2. SERVICES: register what the app needs in the DI container (like Nest providers)
builder.Services.AddControllers();     // find classes ending in "Controller"
builder.Services.AddOpenApi();         // generate the API description (/openapi/v1.json)

// "When someone asks for IRepository<Book>, give them ONE shared InMemoryRepository<Book>."
// Singleton because the data lives inside the object and must survive between requests.
builder.Services.AddSingleton<IRepository<Book>, InMemoryRepository<Book>>();

// 3. BUILD: no more registrations after this line
var app = builder.Build();

// Seed data: ask the container for the repository and add some books (ids 1, 2, 3).
var bookRepository = app.Services.GetRequiredService<IRepository<Book>>();
bookRepository.Add(new Book { Title = "Clean Code", Author = "Robert C. Martin", Year = 2008 });
bookRepository.Add(new Book { Title = "The Pragmatic Programmer", Author = "Andrew Hunt, David Thomas", Year = 1999 });
bookRepository.Add(new Book { Title = "Domain-Driven Design", Author = "Eric Evans", Year = 2003, IsAvailable = false });

// 4. MIDDLEWARE: every request passes through these, in order
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                  // /openapi/v1.json
    app.UseSwaggerUI(options =>        // /swagger: interactive page that reads that JSON
    {
        options.SwaggerEndpoint("/openapi/v1.json", "LibraryApi v1");
    });
}

app.UseHttpsRedirection();             // http → https (warns locally when only http is configured)

app.UseAuthorization();                // does nothing until auth is added (Week 3)

app.MapControllers();                  // connect URLs to controller methods via [Route]/[HttpGet]...

// 5. RUN: start listening for requests
app.Run();

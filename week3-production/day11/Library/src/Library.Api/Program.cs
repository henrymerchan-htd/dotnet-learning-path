// =====================================================================
//  Day 11: the Day 10 API split into 4 projects (Clean Architecture)
//    Library.Api            HTTP: controllers, error handling, THIS file   (the waiter)
//    Library.Application    rules: services, DTOs, interfaces             (the chef)
//    Library.Infrastructure EF Core + SQL Server, migrations              (the storage room)
//    Library.Domain         entities: Book, Member, Loan, Genre           (the recipes)
//  Run (from src/Library.Api): dotnet watch   → http://localhost:5071/swagger
// =====================================================================

using System.Text.Json.Serialization;
using Library.Api.ErrorHandling;
using Library.Application;
using Library.Application.Options;
using Library.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ── HTTP (this project) ──────────────────────────────────────────────
// Enums as text in JSON ("Overdue"), OpenAPI, lowercase URLs (Location: /api/members/3).
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// ProblemDetails (RFC 9457) for EVERY error, with "instance" = "POST /api/loans".
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance =
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
    };
});

// Exception handlers, tried in THIS order: database rules → 409, anything else → 500.
builder.Services.AddExceptionHandler<DatabaseExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// ── THE LAYERS (Day 11) ──────────────────────────────────────────────
// Each layer registers its own classes. Program.cs is the ONLY place that knows all of them:
// it plugs Infrastructure's implementations into Application's interfaces.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);

// Settings for Application, read from the "Library" section of appsettings.json.
builder.Services.Configure<LibraryOptions>(builder.Configuration.GetSection(LibraryOptions.SectionName));

// The real clock (tests can register a fake TimeProvider instead).
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

// ── PIPELINE (order matters) ─────────────────────────────────────────
app.UseExceptionHandler();   // first: wraps everything after it
app.UseStatusCodePages();    // empty 404/405 → ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Library API v1"));
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync();

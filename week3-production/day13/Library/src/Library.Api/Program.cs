// =====================================================================
//  Day 11: the Day 10 API split into 4 projects (Clean Architecture)
//    Library.Api            HTTP: controllers, error handling, THIS file   (the waiter)
//    Library.Application    rules: services, DTOs, interfaces             (the chef)
//    Library.Infrastructure EF Core + SQL Server, migrations              (the storage room)
//    Library.Domain         entities: Book, Member, Loan, Genre           (the recipes)
//  Run (from src/Library.Api): dotnet watch   → http://localhost:5071/swagger
// =====================================================================

using System.Text.Json.Serialization;
using Library.Api.Authorization;
using Library.Api.ErrorHandling;
using Library.Api.Security;
using Library.Application;
using Library.Application.Options;
using Library.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;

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

// Day 13 Step 2: AUTHENTICATION = "who are you?" (NestJS: PassportModule + JwtStrategy).
// The API only CHECKS tokens; a login server (the "issuer") creates them.
// AddJwtBearer() with no code reads its settings from configuration:
//   "Authentication:Schemes:Bearer": { "ValidIssuer", "ValidAudiences", "SigningKeys" | "Authority" }
// Development: `dotnet user-jwts` wrote those settings (appsettings.Development.json + the signing
// key in User Secrets). Production: the company's login server (e.g. Entra ID) via "Authority".
// So no key or issuer is hard-coded here.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

// AUTHORIZATION = "are you allowed?" ([Authorize], roles and policies: Steps 3–4).
// Day 13 Step 4: named policies + a custom handler, registered in Authorization/AuthorizationSetup.cs.
builder.Services.AddLibraryAuthorization();

// Day 13 Step 7: CORS + rate limiting (Security/SecuritySetup.cs), settings in "Security".
builder.Services.AddLibrarySecurity(builder.Configuration);
var app = builder.Build();

// ── PIPELINE (order matters) ─────────────────────────────────────────
app.UseExceptionHandler();   // first: wraps everything after it
app.UseStatusCodePages();    // empty 404/405 → ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Library API v1"));
}

// Day 13 Step 7: HSTS tells browsers "always use HTTPS for this site" (a response header).
// Not in Development: browsers remember it, and it would break plain http://localhost.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseHttpsRedirection();                      // http:// → 307 to https://
app.UseCors(SecuritySetup.FrontendCorsPolicy);  // Day 13: before auth, so browser "preflight" OPTIONS calls get their answer
app.UseAuthentication();   // Day 13: reads the token → HttpContext.User (WHO). Must come before...
app.UseRateLimiter();      // Day 13: ...this (it limits PER USER, so it needs to know who) and...
app.UseAuthorization();    // ...this: checks [Authorize] (ALLOWED?).
// Day 13 Step 3: SECURE BY DEFAULT. RequireAuthorization() = "every CONTROLLER endpoint needs a
// logged-in user", unless the action says otherwise: [AllowAnonymous] (public reads) or a stricter
// [Authorize(Roles = ...)]. A NEW endpoint someone forgets to annotate is protected, not public.
// (NestJS: a global APP_GUARD with JwtAuthGuard + a @Public() decorator.)
// Why not options.FallbackPolicy? It ALSO runs for URLs that match no endpoint, so an unknown
// URL answered 401 instead of 404. This only touches the controllers.
app.MapControllers().RequireAuthorization();

await app.RunAsync();

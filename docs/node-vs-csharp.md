# Node → C# notes

One line per new idea: "In Node I'd do X, in C# it's Y". Collected while working through the [learning plan](learning-plan.md).

## Week 1 — the language

### Tooling

- `npm init` / `nest new` → `dotnet new console` / `dotnet new webapi`
- `package.json` → `.csproj`; `npm install foo` → `dotnet add package Foo` (NuGet)
- `nodemon` → `dotnet watch` (Ctrl+R restarts when hot reload can't apply a change)
- `import { Book } from './models/book'` (file-based) → `using LibraryApi.Models;` (namespace-based, no file paths; every file in the project compiles together)
- Types in the same namespace see each other without any `using`
- In a top-level `Program.cs`, type declarations (class, record, enum) must come **after** all statements (error CS8803)

### Types and syntax

- `number` → `int`, `long`, `double`, `decimal` (money), `float` (games/graphics)
- `0.1 + 0.2 !== 0.3` in both, unless you use `decimal` (`0.1m + 0.2m == 0.3m`)
- `let x = 5` → `var x = 5`, but the type is fixed forever (`var` is not `any`)
- `` `Hello ${name}` `` → `$"Hello {name}"`; multi-line → raw strings `"""..."""`
- `===` → `==` (C# never coerces types, so there's no `===`)
- Truthy/falsy (`if (count)`) → must be a real `bool` (`if (count > 0)`)
- `name || "default"` → `name ?? "default"` (`||` always returns a `bool` in C#)
- `and` / `or` / `not` → `&&` / `||` / `!` (the words only exist inside `is` patterns: `x is > 0 and < 10`)
- Indentation doesn't matter; braces do. An `if` without braces controls only the next statement
- `arr[10]` → `undefined` in TS; in C# it throws `IndexOutOfRangeException`

### Functions

- Return type comes **first**: `int Add(int a, int b)`, not `add(a: number, b: number): number`
- `(a, b) => a + b` → the same lambda, typed as `Func<int, int, int>` (last type = return); no return value → `Action<T>`
- Generators `function*` / `yield` → methods returning `IEnumerable<T>` with `yield return`
- Destructuring `const [min, max] = f()` → tuples: `var (min, max) = F();`
- Optional params `f(x, y = 1)` → `void F(int x, int y = 1)`; named args `F(y: 2, x: 1)`

### Classes and types

- Structural typing (same shape = compatible) → nominal typing: a class must say `: IPrintable`
- `T extends { id: number }` → an interface (`IEntity`) + `where T : IEntity`
- TS `type` with value equality → `record` (`==` compares values; `with` makes modified copies)
- Objects are always references in JS → C# has `class` (reference, shared) **and** `struct` (value, copied on assignment)
- `this.name = name` is required in TS → optional in C#, only needed when a parameter has the same name as a field
- `private` in C# = private to the **class**, not the object (a method can read another instance's private fields)
- `abstract` methods → same idea; parent methods must be `virtual` to be overridden (`override`), TS allows it by default
- `static` → shared by the class, called on the class name (`Math.Sqrt`), can't touch instance fields directly

### Collections and LINQ

- Array `[]` (can grow) → `List<T>`; C# arrays (`int[]`) have a fixed size
- `Map` → `Dictionary<TKey,TValue>` (use `TryGetValue` to avoid exceptions); `Set` → `HashSet<T>`
- `.length` → `.Length` (arrays) / `.Count` (lists)
- `.map/.filter/.find/.some/.every/.reduce` → `.Select/.Where/.FirstOrDefault/.Any/.All/.Aggregate`
- LINQ is **lazy**: a query runs when you loop over it or call `ToList()`/`Count()`/`First()`
- `EventEmitter.on` → C# `event` + `+=`

### Async and errors

- `Promise<T>` → `Task<T>`; `Promise<void>` → `Task`
- `Promise.all` → `Task.WhenAll`; `Promise.race` → `Task.WhenAny`
- Forgetting `await` gives you the Task (the "buzzer"), not the value, same as a Promise
- Never `.Result` / `.Wait()` (blocks, can deadlock) and never `async void` (except UI event handlers)
- Abort controllers → `CancellationToken` passed down through every async call
- `try/finally` for cleanup → `using` / `IDisposable` (and `await using` for async cleanup)

## Week 2 — Web API

### ASP.NET Core vs NestJS

- `main.ts` + `AppModule` → `Program.cs`: builder → services → `Build()` → middleware → `Run()`
- `@Controller('books')` → `[Route("api/[controller]")]` on a class ending in `Controller`
- `@Get(':id')` + `ParseIntPipe` → `[HttpGet("{id:int}")]` (the `:int` constraint returns 404 for non-numbers)
- `@Body()` / `@Query()` / `@Param()` → `[FromBody]` / `[FromQuery]` / route parameters
- `throw new NotFoundException()` → `return NotFound();` (return results instead of throwing)
- `@Post()` returns 201 automatically → `CreatedAtAction(nameof(GetById), new { id }, item)` adds the `Location` header
- `app.get(...)` in Express → Minimal APIs: `app.MapGet(...)` with `TypedResults`
- `@nestjs/swagger` → `AddOpenApi()` + a UI (Swagger UI or Scalar); `.http` files instead of Postman collections

### Dependency injection

- Nest providers are singletons by default → in ASP.NET you choose a lifetime on every registration; **Scoped** is the usual choice for services
- `Scope.DEFAULT` → Singleton; `Scope.REQUEST` → Scoped; `Scope.TRANSIENT` → Transient
- In Nest, request scope bubbles up to the injector → in ASP.NET, a Singleton injecting a Scoped service is an error in Development (a captive dependency)
- A Singleton that needs a Scoped service (e.g. a background job using the DB) → inject `IServiceScopeFactory` and create a scope each time
- Two services injecting the same Scoped `DbContext` in one request share it → one `SaveChanges()` saves both (TypeORM needs the transaction passed around)

### Configuration and logging

- `.env` + `ConfigModule` → `appsettings.json` + `appsettings.{Environment}.json` + env vars (`Section__Key`) + User Secrets
- `NODE_ENV` → `ASPNETCORE_ENVIRONMENT` (defaults to Production when unset)
- `configService.get('X')` → `IOptions<T>`: a class filled from a config section (typed, no magic strings)
- Git-ignored `.env` for secrets → `dotnet user-secrets` (stored outside the project folder; Development only)
- `new Logger(Service.name)` → inject `ILogger<Service>`; use templates `"Book {BookId}"`, never `$"..."`, so values become searchable fields

## Open questions

- (add questions for the team here)

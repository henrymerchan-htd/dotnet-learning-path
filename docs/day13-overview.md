# Day 13 overview: auth and security

Solution: [`week3-production/day13/Library`](../week3-production/day13/Library). It's the Day 12 solution ([overview](day12-overview.md)) plus authentication, authorization, CORS, HSTS and rate limiting. It has its own User Secrets and database (`LibraryDay13`). **107 tests**, 0 warnings.

## 1. The big picture

```
request  "Authorization: Bearer <JWT>"
  │
  ├─ UseExceptionHandler / UseStatusCodePages      every error → ProblemDetails (Day 10)
  ├─ UseHsts (not Development) / UseHttpsRedirection
  ├─ UseCors("Frontend")         which WEBSITES may call us from a browser
  ├─ UseAuthentication           WHO are you?   bad or missing token → 401
  ├─ UseRateLimiter              too many requests from this user/IP? → 429
  ├─ UseAuthorization            ALLOWED?       [Authorize(Policy)] fails → 403
  └─ MapControllers().RequireAuthorization()     secure by default: login needed unless [AllowAnonymous]
        │
        └─ inside the action: resource-based check (ActForMember) → 403, then validation → 400, then the service
```

| Status | Meaning |
| --- | --- |
| **401** Unauthorized | "Who are you?" No token, or a bad one (expired, wrong issuer/audience, bad signature) |
| **403** Forbidden | "I know you, but you can't do this" (wrong role, or someone else's member) |
| **429** Too Many Requests | over the rate limit; `Retry-After` says when to try again |

## 2. Who can do what

| Endpoint | Who | Rule |
| --- | --- | --- |
| every `GET` | anyone | `[AllowAnonymous]` (ReportsController: on the class) |
| `POST/PUT/DELETE /api/books`, `POST /api/members` | librarians | `[Authorize(Policy = Policies.Librarian)]` |
| `POST /api/loans`, `/return`, `/renew` | a librarian, or the member themselves | logged in + `ActForMember` (resource-based) |
| `/api/me`, `/api/debug/throw`, any **new** endpoint | any logged-in user | `MapControllers().RequireAuthorization()` |

## 3. New and changed files

| File | What it does |
| --- | --- |
| `Program.cs` | `AddAuthentication().AddJwtBearer()` (settings from config), `AddLibraryAuthorization()`, `AddLibrarySecurity()`, the middleware order above |
| `Authorization/Policies.cs` | the names: `Policies.Librarian`, `Policies.ActForMember`, `Roles.Librarian`, the `member_id` claim |
| `Authorization/SameMemberOrLibrarian.cs` | requirement + handler: a librarian → any member; otherwise the `member_id` claim must equal the member |
| `Authorization/AuthorizationSetup.cs` | `AddLibraryAuthorization()`: every policy + the handler in one place |
| `Security/SecuritySetup.cs` | `AddLibrarySecurity()`: the CORS policy + the per-client fixed-window rate limiter (429 as ProblemDetails) |
| `Controllers/MeController.cs` | **new**: `GET /api/me` shows the claims from your token |
| `Controllers/*` | `[AllowAnonymous]` on reads, `[Authorize(Policy = ...)]` on librarian writes, 401/403 in `[ProducesResponseType]` |
| `Controllers/LoansController.cs` | `CanActForMemberAsync(memberId)` → `IAuthorizationService.AuthorizeAsync(User, memberId, "ActForMember")` |
| `appsettings.json` | `"Security": { AllowedOrigins, PermitLimit 100, WindowSeconds 60 }` |
| `appsettings.Development.json` | `Authentication:Schemes:Bearer` (from `dotnet user-jwts`) + dev CORS origins |
| `Library.Api.csproj` | `JwtBearer` 10.0.16 + a security pin `Microsoft.Bcl.Cryptography` 10.0.16 (NU1903) + a new `UserSecretsId` |
| `Library.Api.http` | `@librarianToken` + `Authorization: Bearer` on every write: **57/57 match** |
| `bruno/` | **new**: a Bruno collection, 35 requests (401/403/member rule). Tokens in a git-ignored `.env` |

## 4. Tests: 75 → 107

| File | New | What it proves |
| --- | --- | --- |
| `Authorization/TestAuth.cs` | — | the tests sign their own tokens with a **random in-memory key**; `UseTestJwt()` makes the API trust it (the real JwtBearer validation still runs) |
| `Authorization/AuthorizationTests.cs` | 20 | writes without a token → 401; a member on librarian endpoints → 403; borrowing for another member → 403; 401 before 400; bad tokens (expired, wrong issuer, wrong audience, another key, garbage) → 401; a **tampered** token → 401 |
| `Authorization/SameMemberOrLibrarianHandlerTests.cs` | 6 | the policy handler alone (no HTTP) |
| `Database/LoansDatabaseTests.cs` | +3 | real SQL: a member manages their own loan, can't touch someone else's, a missing loan → 404 |
| `Security/RateLimitingAndCorsTests.cs` | 3 | the 4th request → 429 + `Retry-After`; each user has their own limit; CORS preflight allowed vs unknown origin |

The factories pin `Security:PermitLimit = 100000`, so normal tests never hit a random 429.

**Proof:** a handler that always says yes broke 5 tests (unit + HTTP + SQL). Removing `.RequireAuthorization()` broke 3 (anonymous users could borrow/return/renew).

## 5. The ideas, one line each

| Idea | Remember |
| --- | --- |
| **Authentication vs authorization** | Who are you (401) vs are you allowed (403). |
| **JWT** | A signed ID card: header.payload.signature. Anyone can **read** it, nobody can **change** it. No secrets inside. |
| **Claims** | Facts in the token: `sub`, `name`, `role`, `iss` (who made it), `aud` (who it's for), `exp`. |
| **`AddJwtBearer()` + config** | Issuer, audiences and keys come from configuration. Dev: `dotnet user-jwts`. Prod: `"Authority"` of the IdP. |
| **`dotnet user-jwts`** | Creates dev tokens and the signing key (in User Secrets). `--role`, `--claim member_id=2`. |
| **Secure by default** | `MapControllers().RequireAuthorization()` + `[AllowAnonymous]` on reads. (`FallbackPolicy` also turned unknown URLs into 401.) |
| **Policies** | Named rules (`[Authorize(Policy = ...)]`); the logic lives in one place. |
| **Requirement + handler** | What must be true + how to check it. Not calling `Succeed` = no. |
| **Resource-based authorization** | When the rule needs data (the member in the body or a DB row): `IAuthorizationService.AuthorizeAsync(User, resource, policy)` inside the action → `Forbid()`. |
| **Transitive vulnerabilities** | `dotnet list package --vulnerable --include-transitive`; fix with a direct `PackageReference` to the patched version. |
| **Identity vs IdP** | Identity = your own users table and login. An IdP (Entra ID, Auth0...) = they log people in; the API only checks tokens. |
| **`oid` / `sub`** | The user's permanent id in the IdP. Map it to your own records (`Members.ExternalUserId`), never by name/email. |
| **HS256 vs RS256** | One shared secret (dev/tests) vs a private key that signs + a public key that checks (real IdPs). |
| **CORS** | A browser-only rule about which websites may call you. Not protection against curl or servers. |
| **HTTPS / TLS** | Encryption + integrity + server identity (certificate). HSTS: the browser always uses HTTPS. Often terminated at a gateway. |
| **Rate limiting** | Fixed window per user/IP → 429 + `Retry-After`. After `UseAuthentication` (it needs to know who). |
| **Secrets** | Dev: User Secrets. Prod: environment variables / Key Vault. Never in appsettings or git. |

## 6. Quick reference

```csharp
// Program.cs
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("Librarian", p => p.RequireRole("Librarian"));
    o.AddPolicy("ActForMember", p => p.RequireAuthenticatedUser().AddRequirements(new SameMemberOrLibrarianRequirement()));
});
builder.Services.AddSingleton<IAuthorizationHandler, SameMemberOrLibrarianHandler>();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();

// Controllers
[AllowAnonymous] [HttpGet] ...
[Authorize(Policy = Policies.Librarian)] [HttpPost] ...
if (!(await _authorization.AuthorizeAsync(User, request.MemberId, Policies.ActForMember)).Succeeded) return Forbid();
```

```bash
# Dev tokens (inside src/Library.Api)
dotnet user-jwts create --name ana --role Librarian
dotnet user-jwts create --name luis --claim member_id=2
dotnet list package --vulnerable --include-transitive
```

### NestJS → .NET (new today)

| NestJS | .NET |
| --- | --- |
| `PassportModule` + `JwtStrategy` | `AddAuthentication().AddJwtBearer()` |
| `@UseGuards(AuthGuard('jwt'))` / global `APP_GUARD` | `[Authorize]` / `MapControllers().RequireAuthorization()` |
| `@Public()` | `[AllowAnonymous]` |
| `@Roles()` + `RolesGuard` | `[Authorize(Policy = ...)]` + `RequireRole` |
| a custom guard reading `req.body` | `AuthorizationHandler<TRequirement, TResource>` + `IAuthorizationService` |
| `req.user` | `User` (`ClaimsPrincipal`) |
| `throw new ForbiddenException()` | `return Forbid();` |
| `app.enableCors()` | `AddCors` + `UseCors` |
| `@nestjs/throttler` | `AddRateLimiter` + `UseRateLimiter` |
| `helmet()` (HSTS) | `UseHsts()` |
| `npm audit` + `overrides` | `dotnet list package --vulnerable` + a direct `PackageReference` |

## 7. Questions to ask the team

1. Which IdP: Entra ID, Entra External ID, Auth0, Okta, Keycloak? `Microsoft.Identity.Web` or plain `AddJwtBearer`?
2. Where are the roles defined, and how do we map a login (`oid`/`sub`) to our own users?
3. How do I get a token for local development?
4. Does the API terminate TLS, or a gateway? Do we use forwarded headers?
5. Where do rate limiting and CORS live: the app, API Management, or a gateway?
6. Where are production secrets: Key Vault, environment variables, a pipeline library?
7. For "not yours" resources, do we return 403 or 404?

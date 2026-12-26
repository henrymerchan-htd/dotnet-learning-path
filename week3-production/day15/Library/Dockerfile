# =====================================================================
#  Day 14 Step 6: the Library API as a Docker image.
#  Build (from week3-production/day14/Library):  docker build -t library-api .
#  Run:  docker run -p 8080:8080 -e ConnectionStrings__Library="..." library-api
#
#  MULTI-STAGE build: two images in one file.
#    stage "build"   = the big SDK image (compiler, NuGet)  → compiles and publishes
#    stage "migrator"= a small image with ONE file: the EF Core migrations bundle (Step 7)
#    stage "runtime" = the small ASP.NET image (runtime only) → gets ONLY the published files
#  The final image has no SDK and no source code: smaller and safer.
# =====================================================================

# ---------- Stage 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1) Copy ONLY the project files first, then restore.
#    Docker caches each step (a "layer"). The .csproj files rarely change, so the slow NuGet
#    restore is reused from cache when you only edit .cs files. (NestJS: COPY package*.json → npm ci.)
# Day 15: the shared build settings (analyzers, style rules) apply inside Docker too.
COPY Directory.Build.props .editorconfig ./
COPY src/Library.Domain/Library.Domain.csproj                 src/Library.Domain/
COPY src/Library.Application/Library.Application.csproj       src/Library.Application/
COPY src/Library.Infrastructure/Library.Infrastructure.csproj src/Library.Infrastructure/
COPY src/Library.Api/Library.Api.csproj                       src/Library.Api/
RUN dotnet restore src/Library.Api/Library.Api.csproj

# 2) Now the source code, then publish (Release build + only what's needed to run).
COPY src/ src/
RUN dotnet publish src/Library.Api/Library.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# ---------- Stage 2: the migrations bundle (Day 14 Step 7) ----------
# A MIGRATION BUNDLE = one executable file that applies the EF Core migrations, like
# "dotnet ef database update" but WITHOUT the SDK, the source code or the dotnet-ef tool.
# docker compose runs it ONCE before the API starts (the "migrate" service).
FROM build AS bundle
RUN dotnet tool install --global dotnet-ef --version 10.0.16
ENV PATH="$PATH:/root/.dotnet/tools"
# dotnet ef starts Program.cs to find the DbContext, and AddInfrastructure insists that a
# connection string EXISTS. It is never used here (nothing connects at build time).
ENV ConnectionStrings__Library="Server=unused;Database=unused"
RUN dotnet ef migrations bundle \
    --project src/Library.Infrastructure \
    --startup-project src/Library.Api \
    --configuration Release \
    --output /app/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrator
WORKDIR /app
USER $APP_UID
COPY --from=bundle /app/efbundle .
# sh -c so that $ConnectionStrings__Library (set by docker compose) is expanded at run time.
ENTRYPOINT ["sh", "-c", "./efbundle --connection \"$ConnectionStrings__Library\""]

# ---------- Stage 3: runtime (the API; the LAST stage = the default "docker build" target) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# The .NET images listen on port 8080 (ASPNETCORE_HTTP_PORTS=8080) and come with a non-root
# user called "app". Running as root inside a container is a classic security finding.
USER $APP_UID
EXPOSE 8080

# Production by default: no Swagger, no User Secrets, HSTS on. Settings come from ENVIRONMENT
# VARIABLES at "docker run" time:  ConnectionStrings__Library  (":" in config = "__" in env vars).
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Library.Api.dll"]

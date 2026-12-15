#!/usr/bin/env bash
# dotnet-learning setup for macOS. Run from this folder:  bash setup.sh
set -u
cd "$(dirname "$0")"
ok()   { printf "  \033[32m✓\033[0m %s\n" "$1"; }
warn() { printf "  \033[33m!\033[0m %s\n" "$1"; }

echo "1) .NET 10 SDK"
if command -v dotnet >/dev/null && dotnet --list-sdks | grep -q '^10\.'; then
  ok "found: $(dotnet --list-sdks | grep '^10\.' | tail -1)"
else
  warn "not found - installing .NET 10 SDK into ~/.dotnet"
  curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
  bash /tmp/dotnet-install.sh --channel 10.0
  if ! grep -q 'DOTNET_ROOT' ~/.zshrc 2>/dev/null; then
    {
      echo ''
      echo '# .NET SDK'
      echo 'export DOTNET_ROOT="$HOME/.dotnet"'
      echo 'export PATH="$PATH:$DOTNET_ROOT:$DOTNET_ROOT/tools"'
    } >> ~/.zshrc
  fi
  export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$PATH:$DOTNET_ROOT:$DOTNET_ROOT/tools"
  ok "installed: $(dotnet --version)  (open a new terminal afterwards)"
fi
export PATH="$PATH:$HOME/.dotnet/tools"

echo "2) EF Core CLI (dotnet-ef)"
if dotnet tool list -g | grep -q dotnet-ef; then
  dotnet tool update -g dotnet-ef >/dev/null && ok "dotnet-ef up to date"
else
  dotnet tool install -g dotnet-ef >/dev/null && ok "dotnet-ef installed"
fi

echo "3) Docker + SQL Server"
if ! command -v docker >/dev/null; then
  warn "Docker not found. Install Docker Desktop: https://www.docker.com/products/docker-desktop/"
  warn "Apple Silicon: Settings > General > enable 'Use Rosetta for x86_64/amd64 emulation'. Then re-run this script."
elif ! docker info >/dev/null 2>&1; then
  warn "Docker is installed but not running. Open Docker Desktop and re-run this script."
else
  docker compose up -d && ok "SQL Server starting on localhost:1433 (user: sa)"
fi

echo "4) Smoke test"
dotnet --info | grep -m1 -E 'Version|Versión' || true
ok "setup finished. Next: open this folder in your IDE and start week1-csharp/day01"

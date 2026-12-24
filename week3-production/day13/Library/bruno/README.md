# Bruno collection: Library API (Day 13)

1. Start the API: `dotnet watch --project src/Library.Api` (http://localhost:5071).
2. Copy `.env.sample` to `.env` (git-ignored) and paste two dev tokens:
   ```bash
   cd src/Library.Api
   dotnet user-jwts create --name ana --role Librarian --output token   # → ANA_TOKEN
   dotnet user-jwts create --name luis --claim member_id=2 --output token  # → LUIS_TOKEN (member 2)
   ```
3. In Bruno: open this `bruno` folder as a collection, pick the **Local** environment, and run
   the folders in order (or "Run collection"). Each request has `assert` checks.

Folders 3–5 create their own book/member/loan and save the ids in runtime variables,
so they can be run again and again.

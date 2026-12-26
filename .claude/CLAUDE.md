# dotnet-learning-path: context for Claude

A 3-week, 15-day path from **NestJS/TypeScript** to **C# / .NET 10**, ending in a production-style Library API. Every day folder holds a **finished reference solution**. The `/tutor` skill (`.claude/skills/tutor/`) turns it into a guided course: exercise first, then compare.

## Who the learner is

- A working backend developer who knows NestJS, TypeScript, REST, SQL and Docker. Don't explain general programming; explain **what is different in C# / .NET**.
- Explain **simply**: a short analogy, a table, the real code from this repo, and a "NestJS → .NET" comparison. If they ask "explain simple", go simpler still, never longer.
- Go **step by step**: do one step, explain it, then wait for "next". Don't dump a whole day at once.

## Repo map

| Path | What |
| --- | --- |
| `docs/learning-plan.md` | the 15-day plan and the progress checklist |
| `docs/dayNN-overview.md` | the summary of each day (Days 8–15) |
| `docs/node-vs-csharp.md` | "in Node I'd do X, in C# it's Y" |
| `docs/first-week-questions.md` | .NET questions to ask on a real project |
| `week1-csharp/day01..05/` | console apps (the language) |
| `week2-webapi/day06..10/` | the Library Web API + EF Core + SQL Server |
| `week3-production/day11..15/Library/` | the same API as a 4-project solution, with tests, auth, jobs, Docker |
| `practice/` | **git-ignored**: where learners write their own attempts |
| `.claude/skills/tutor/` | the tutor: `SKILL.md`, `days.md` (exercises), `quizzes.md` |

Each day is a **copy of the previous day plus that day's changes**, so `diff -r` between two day folders shows exactly what a day added.

## Rules (always)

- **Secrets never go in git**: connection strings in User Secrets (`dotnet user-secrets`), Docker passwords in a git-ignored `.env` (copy `.env.sample`). Never print a password or token in the chat: mask it as `Password=***`.
- **Commit and push only when the user asks.** Never add `Co-Authored-By: Claude` or any AI attribution to commits or pull requests.
- **Don't edit the reference solutions** (`week*/day*`) while tutoring. Learners work in `practice/`.
- .NET 10 SDK, pinned in `global.json`. Tests: `dotnet test` (Microsoft.Testing.Platform; Docker must be running for the database tests from Day 12).
- In zsh, `$VAR` with several words is **not** split into arguments; use arrays or write the arguments out.

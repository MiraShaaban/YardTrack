# YardTrack — rules for Claude Code

## What this project is
A small RoRo terminal yard app: vehicle check-in, yard positions, damage inspections, storage billing.
Read `PLAN.md` for scope and `DOMAIN.md` for business terms. Do not add features outside the current step.

## Stack
- C# / .NET, nullable reference types ON, warnings as errors
- EF Core + SQL Server
- Blazor (Web project)
- xUnit for tests

## Structure
- `YardTrack.Domain` — entities and business rules. No references to EF Core, Blazor or any infrastructure.
- `YardTrack.Infrastructure` — DbContext, entity configurations, migrations.
- `YardTrack.Web` — Blazor pages only. No business rules in pages.
- `tests/` — xUnit tests.

## Rules
- Money is `decimal`. Never `double` or `float`.
- Dates for business rules use the terminal's local date (`DateOnly` where only the date matters). Never `DateTime.Now`; take time from an injected clock so tests can control it.
- Business rules live in the Domain project and have unit tests.
- Every new business rule comes with tests, including boundary cases.
- Never edit an existing migration. Add a new one.
- Never overwrite history (slot moves, inspections). Add new records.
- Follow the existing pattern in the code. If you think the pattern is wrong, say so — do not silently change it.

## Before saying a task is done
1. `dotnet build` succeeds with no warnings.
2. `dotnet test` passes.
3. List what you changed and anything you assumed. Assumptions about business rules must be asked, not guessed.

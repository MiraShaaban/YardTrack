# YardTrack

[![CI](https://github.com/MiraShaaban/YardTrack/actions/workflows/ci.yml/badge.svg)](https://github.com/MiraShaaban/YardTrack/actions/workflows/ci.yml)

A small yard app for a RoRo (roll-on/roll-off) vehicle terminal. It is a portfolio project built with **C# / .NET 10, EF Core, SQL Server, Blazor and xUnit**. It is not affiliated with any company.

## The domain in 5 lines

- New cars arrive by ship at a RoRo terminal, are driven off, parked in the yard, and later leave by truck, train or ship.
- **Check-in:** each car is identified by its VIN (17 characters, never I/O/Q). The check digit in position 9 is required only for North American cars.
- **Yard:** a car occupies one slot at a time. Every move is kept as history.
- **Inspections:** damage is recorded at discharge (off the ship) and at gate-out. Damage that is new or worse at gate-out happened in the terminal.
- **Storage billing:** the customer pays per calendar day after their free days. Days are counted on the terminal's local calendar, not UTC.

## Features

- **Dashboard** (`/`): vehicles in the terminal, yard slots total/used/free, parked vs not parked, vehicles per voyage, storage charges per customer. The counts run in SQL.
- **Vehicles** (`/vehicles`): list, check-in with VIN validation, and gate-out.
- **Yard** (`/yard`): slot grid. Park, move and view the move history of a vehicle.
- **Inspections** (`/vehicles/{id}/inspections`): sign off a discharge or gate-out inspection with damage lines (area + type + severity), and compare discharge with gate-out.
- **Billing** (`/billing`): storage charge per vehicle and totals per customer and currency, as of a chosen date.

## Rules I'm proudest of

- **Terminal calendar days, not UTC.** A gate-out at 23:30 UTC is already the next day in Beirut, and the offset changes with summer time. See `TerminalCalendar.cs` and `TerminalCalendarTests` (winter and summer cases).
- **Round once, `MidpointRounding.AwayFromZero`.** Money is `decimal`. Each vehicle's amount is rounded once to 2 decimals (7.125 → 7.13), and a customer total is the sum of the rounded amounts. See `StorageCalculator.cs`, `Rounding_HalfGoesAwayFromZero` and `CustomerTotal_IsSumOfRoundedVehicleAmounts`.
- **Filtered unique indexes.** One car per slot and one slot per car apply only to current rows (`WHERE [ReleasedAt] IS NULL`). The same VIN can't be in the terminal twice at once, but old visits are allowed (`WHERE [GateOutAt] IS NULL`). See `SlotAssignmentConfiguration.cs` and `VehicleConfiguration.cs`.
- **History is never overwritten.** A move closes the current slot assignment and adds a new one at the same instant. A correction to an inspection is a new inspection. See `Move_ToFreeSlot_ReleasesCurrentAndAddsNewAtTheSameInstant`.
- **The latest inspection wins.** The comparison uses the latest discharge and the latest gate-out inspection (by time, then id). Only New or Worse damage counts as terminal damage. Without a discharge inspection the result is "Cannot tell", never "New". See `DamageComparison.cs` and `Correction_LatestInspectionOfEachTypeWins`.
- **VINs are normalised, never "fixed".** Lowercase input and surrounding spaces are accepted. I, O and Q are rejected, not guessed into 1 or 0. See `Vin.cs` and `VinTests`.

## How it was built

I drove [Claude Code](https://claude.com/claude-code) as the coding agent. I used plan mode, with the project rules in [`CLAUDE.md`](CLAUDE.md). I reviewed the plan before every step and the SQL before every migration. I checked each feature myself in the browser and in SQL Server. Every design decision is logged in [`DECISIONS.md`](DECISIONS.md), and every agent mistake I caught is in [`AGENT-MISTAKES.md`](AGENT-MISTAKES.md).

Every pull request runs a GitHub Actions workflow ([`ci.yml`](.github/workflows/ci.yml)) that builds the solution in Release, with warnings as errors, and runs the 227 unit tests.

## Known limits

- **The damage codes are illustrative.** They are a small made-up list in the AIAG/ECG style, not the official code list.
- A tariff change during a stay is not handled: the current tariff is always used.
- Bills are calculated when the page loads. Nothing is stored, and payments are not recorded.
- Billing loads all visits and filters them in C#.
- "Inspections are never edited" is enforced in the C# code only, not in the database. Someone with direct SQL access could still change rows.
- A customer or voyage id that doesn't exist is caught only by the database foreign key.
- No login or user accounts.

## How to run

Prerequisites: the **.NET 10 SDK** and **SQL Server Express** (`localhost\SQLEXPRESS`) with Windows authentication. The connection string is in `src/YardTrack.Web/appsettings.Development.json`.

```bash
# create the database (dotnet-ef is pinned in the local tool manifest)
dotnet tool restore
dotnet ef database update --project src/YardTrack.Infrastructure --startup-project src/YardTrack.Web

# run the app; in Development it adds test customers, voyages and yard slots
dotnet run --project src/YardTrack.Web

# run the tests (no database needed)
dotnet test
```

## Screenshots

![Dashboard](docs/screenshots/dashboard.png)

![Yard](docs/screenshots/yard.png)

![Inspections](docs/screenshots/inspections.png)

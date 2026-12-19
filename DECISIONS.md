# Decisions

One entry per decision. Keep it short.

## YYYY-MM-DD — Title
- **Question:**
- **Options considered:**
- **Decision:**
- **Why:**




## 2026-12-17 — GitHub instead of Azure DevOps
- **Question:** Where to host code, work items and CI?
- **Options considered:** Azure DevOps (same as Logisoft), GitHub
- **Decision:** GitHub
- **Why:** Azure DevOps now requires a linked Azure subscription. GitHub gives the same workflow (repo, branches, pull requests, CI with Actions) for free.

## 2026-12-17 — Split into 4 projects
- **Decision:** Domain, Infrastructure, Web, Domain.Tests. Domain references nothing.
- **Why:** Business rules (VIN, billing) can be tested without a database or UI.

## 2026-12-17 — .slnx solution format
- **Decision:** YardTrack.slnx instead of .sln as written in the plan.
- **Why:** New .NET 10 default, simpler XML, works with VS Code C# Dev Kit.

## 2026-12-17 — dotnet-ef pinned locally
- **Decision:** Local tool manifest with dotnet-ef 10.0.16, at the repo root (.NET 10 default location).
- **Why:** My global tool was 11.x, which doesn't match EF Core 10. Pinning means anyone (and CI) uses the same version.

## 2026-12-17 — Full Blazor template
- **Decision:** Full template instead of the agent's recommended empty one.
- **Why:** I need a side menu and styling for 5 pages. I'll delete the Counter and Weather demo pages.

## 2026-12-18 — VIN validation returns a result, not an exception
- **Options considered:** result type, exception, TryCreate with out parameters, both.
- **Decision:** Result type with an error reason (Empty, WrongLength, InvalidCharacter, ForbiddenLetter, CheckDigitMismatch).
- **Why:** A mistyped VIN is normal at check-in, not exceptional. The result shows failure in the method signature, lets the page show a clear reason, and lets tests check the exact reason.

## 2026-12-18 — VIN input normalisation
- **Decision:** Trim spaces at start/end and convert to uppercase. Reject I, O, Q and inner spaces; never "fix" them.
- **Why:** Lowercase is the same car, so rejecting it only slows workers down. Changing O to 0 is guessing and could point to a different car.


## 2026-12-19 — Step 3b: vehicles in the database
- **Vehicle errors:** VehicleResult with one error, same pattern as Vin. Vehicle.Create takes the raw VIN and checks it itself, so a North America car can never skip the check digit.
- **Vin from database:** re-validated with Vin.Create (no check digit). No trusted back door; a corrupt row fails loudly.
- **Gate times:** DateTimeOffset. Billing counts local calendar days, and 23:30 UTC is already the next day in Beirut.
- **Gate-out rules:** not before gate-in, not twice; a rejected gate-out changes nothing.
- **Column lengths:** Make 50, Model 100, VesselName 100, VoyageNumber 20. Unique indexes can't use nvarchar(max).
- **Vehicle checks lengths in the Domain:** typed by users at check-in, so they get a clear error, not a database exception. Customer and Voyage rely on the database for now.
- **Market stored as text:** readable in SQL, and reordering the enum can't silently change existing rows.
- **Make and Model trimmed**, the same as the VIN.

## 2026-12-19 — Step 3c: Vehicles page and check-in
- **Check-in logic:** Domain service (VehicleCheckIn) + interface (IVehicleCheckInStore) implemented in Infrastructure. The duplicate-VIN rule is unit-tested with a fake store, and the Domain still references nothing.
- **Duplicate VIN:** checked before saving; the database unique index catches two users at the same moment and gives the same friendly message.
- **Test data:** Development-only seeder, only when tables are empty. No migration, so nothing reaches production.
- **Gate-in time:** "now" from TimeProvider, stored in UTC, shown in Asia/Beirut.
- **Customer/voyage not chosen:** Domain errors CustomerRequired and VoyageRequired, not a page-only check.
- **Market has no default:** a wrong default would silently apply or skip the check-digit rule.
- **DbContextFactory instead of AddDbContext:** in Blazor Server a scoped context lives for the whole browser session (stale data, not thread-safe), so each operation gets a fresh one.
- **Known limit:** a customer/voyage id that doesn't exist is only caught by the database foreign key.


## Step 4: Yard and gate-out
- Same pattern as check-in: YardOperations (Domain) + IYardStore, implemented by EfYardStore (Infrastructure), YardResult with a YardError enum, messages in Web.
- History is never changed: a move closes the current SlotAssignment (ReleasedAt) and adds a new one. ReleasedAt and the new AssignedAt are the same instant.
- Two filtered unique indexes (WHERE ReleasedAt IS NULL): one car per slot, one slot per car. Old rows don't count.
- Move = two saves in one transaction: the old row must be closed before the new one is added, or the "one slot per car" index rejects it. Both happen or neither does.
- Races: concurrency checks on ReleasedAt and GateOutAt (UPDATE ... WHERE ... IS NULL). The second user gets "changed by another user" instead of overwriting. No schema change.
- Gate-out of a car that was never parked is allowed.
- A VIN is the car, a Vehicle row is one visit. After gate-out the same VIN can be checked in again; the new visit starts with no yard history.
- Extra plain index on SlotAssignments.VehicleId for the move history (the filtered indexes only cover current rows).


## Step 5: Inspections and damage
- An inspection is signed off when saved: never edited or deleted. A correction is a new inspection of the same type; the latest one (by time, then Id) is used in the comparison, the old one stays as history.
- Damage line = area code (2 digits) + type code (2 digits) + severity 1–6, like AIAG/ECG. The code list is small and made up (illustrative), marked as such in the code — not the official list.
- Comparison matches lines by area + type: New and Worse = happened in the terminal; Unchanged; Not found at gate-out = shown for review, never counted.
- Lower severity at gate-out counts as Unchanged (nothing happened in the terminal).
- No discharge inspection: gate-out lines are shown as "Cannot tell", never counted as terminal damage — the terminal can't prove where the damage happened, but the clerk still sees it.
- Same area + type twice in one inspection is refused by the Domain (with the line number) and by a unique index.
- No inspections after gate-out.
- Known limit: "never edited" is enforced in the C# code only, not in the database (no trigger). Someone with direct SQL access could still change rows.

## Step 6: Storage billing
- Tariff per customer: free days, daily rate (decimal(18,2)), currency (3 letters). Existing customers got 5 / 10.00 / USD from the migration.
- Days are counted on the Beirut calendar, never UTC: a gate-out at 23:30 UTC is already the next day in Beirut (and the offset changes with summer time). The conversion is in the Domain and tested in winter and summer.
- Gate-in day is day 1 and the end day counts: days = (end − gate-in) + 1. Chargeable = days − free days, never below 0.
- Money is decimal, rounded once per vehicle to 2 decimals, half away from zero (7.125 → 7.13, not banker's 7.12). A customer total is the sum of the rounded vehicle amounts, per currency.
- A car still in the terminal is billed "as of" a chosen date. A gated-out car is billed up to its gate-out date.
- Bills are calculated when the page loads; nothing is stored.
- Database checks on Customers: free days ≥ 0, rate ≥ 0, currency = 3 capital letters.
- No HasDefaultValue in the EF model: EF would treat 0 free days as "not set" and store 5 instead. Defaults are only in the migration, which I allowed the agent to edit by hand because it was not applied yet.
- Known limits: a tariff change during a stay is not handled (always the current tariff); rates with 3+ decimals exist only in tests; all visits are loaded and filtered in C#.
- Checked by hand: 3 bills on paper (incl. the year change), and a customer changed to 0 free days / EUR — page matched my paper every time.

## Step 7: Dashboard
- Home page (/) is the dashboard; menu says "Dashboard"; template About link removed.
- "In the terminal" = GateOutAt IS NULL; "used slot" = assignment with ReleasedAt IS NULL (same rules as before).
- All counts and groups run in SQL (COUNT, GROUP BY, NOT EXISTS), not by loading rows into C#.
- Free slots are counted in SQL, not as total − used, so used + free = total is a real check.
- Storage reuses the Billing page logic as of today. Labelled "Storage charges", not "owed": it includes gated-out visits and payments are not recorded.
- Checked: I wrote the counts in plain SQL first; EF Core's SQL has the same logic (it also groups by voyage Id, which gives the same result because vessel + voyage number is unique). After parking a car, dashboard and my SQL both changed to 1 used / 29 free.

## Step 8: CI and README
- GitHub Actions workflow "CI" (job build-and-test): on every PR to main and every push to main, on Linux (ubuntu-latest), .NET 10: restore, build in Release with warnings as errors, run all tests.
- Tests need no database, so CI needs no SQL Server and no secrets.
- The time zone id "Asia/Beirut" works on both Windows and Linux, so no test had to change for CI.
- README: every claim points to a file or test name (no line numbers, they go stale), plus honest known limits.

- CI actions updated to checkout@v5 / setup-dotnet@v5 after the first run showed a Node.js 20 deprecation warning (read it instead of ignoring it).
- Repo made public; ruleset "protect main": PR required, status check build-and-test required, no force pushes. Proved it: a PR with a deliberately failing test was red and GitHub blocked the merge; I closed it without merging.
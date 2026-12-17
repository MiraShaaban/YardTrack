# YardTrack — Project Plan

A small RoRo terminal yard app: vehicles arrive by ship, get parked in the yard,
get inspected for damage, and the customer is billed for storage.

Built on Logisoft's stack: **C# / .NET, EF Core, SQL Server, Blazor, xUnit, Azure DevOps**,
using **Claude Code** as the coding agent — driven by me.

---

## Rules for the whole project

1. **I drive.** The agent writes code; I decide the design, check the output, and own the result.
2. **Done is defined before I start.** Each step below has a "Done when" list. I give it to the agent up front.
3. **Nothing is done until I have run it.** Run the app, check the database, run the tests.
4. **Log as I go.** Every design choice → `DECISIONS.md`. Every agent mistake I catch → `AGENT-MISTAKES.md`.
5. **Small steps.** One feature per branch, one pull request each.

---

## Step 0 — Setup (½ day)

Install:
- .NET SDK 8 or 9 (`dotnet --version`)
- SQL Server: LocalDB (Windows) or Docker image `mcr.microsoft.com/mssql/server` (Mac/Linux)
- An editor: Visual Studio / Rider / VS Code with C# Dev Kit
- Git, and Claude Code
- Free Azure DevOps account: one project "YardTrack" with Boards + Repos + Pipelines

**Done when:** `dotnet new console` runs, SQL Server accepts a connection, Claude Code starts in the project folder, empty repo pushed to Azure DevOps.

---

## Step 1 — Learn the domain (2–3 days, no code)

Write `DOMAIN.md` **in my own words**. Answer:

- What is RoRo? What is finished vehicle logistics? Who are the parties (manufacturer, carrier, terminal operator, consignee)?
- What is a bill of lading? A voyage? A manifest?
- What happens to a car from the moment it is unloaded until it leaves the terminal?
- What is a VIN? Its 17 positions? Why is the check digit (position 9) required in North America but not in Europe?
- How is damage recorded? Look up the **AIAG / ECG damage codes** (area, type, severity).
- Why does it matter *when* damage was found (at discharge vs in the yard vs at loading)? Who pays?
- What is storage, free time, and demurrage/dwell charges?

**Done when:** I can explain the life of a car in the terminal in 2 minutes without notes.

---

## Step 2 — Solution skeleton (1 day)

Use **plan mode** first; review the plan before any code is written.

```
YardTrack.sln
├── src/YardTrack.Domain          // entities + business rules, no EF, no UI
├── src/YardTrack.Infrastructure  // EF Core DbContext, migrations, SQL Server
├── src/YardTrack.Web             // Blazor app
└── tests/YardTrack.Domain.Tests  // xUnit
```

Why this split (be ready to argue it): business rules stay testable without a database or UI.

**Done when:** solution builds, one dummy test passes, app opens in browser, first migration creates an empty DB.

---

## Step 3 — Vehicles + VIN validation (3–4 days)

Page: **Vehicles** — list, add, view.

Business rules:
- VIN is exactly 17 characters, letters and digits only, never `I`, `O`, `Q`.
- Check digit (position 9) validated **when the vehicle is for the North American market**.
- The same VIN cannot be "in the terminal" twice at the same time.
- A vehicle belongs to a voyage (vessel + voyage number) and a customer (consignee).

Tests (minimum):
| Input | Expected |
|---|---|
| `1M8GDM9AXKP042788` (NA) | valid — check digit `X` |
| same VIN with position 9 changed (NA) | invalid |
| 16 or 18 characters | invalid |
| contains `O` | invalid |
| lowercase input | decide: normalise or reject → log in DECISIONS.md |
| duplicate VIN already in terminal | rejected |

**Done when:** tests pass, I added a real vehicle through the page and saw the row in SQL Server.

---

## Step 4 — Yard positions (3–4 days)

Page: **Yard** — grid of rows × slots, each slot empty or showing a VIN.

Business rules:
- One vehicle per slot, one slot per vehicle.
- Every move is a new record (history), never an overwrite.
- A vehicle that has gated out cannot be moved.

**Done when:** I can park, move, and see the move history of a vehicle; double-booking a slot fails with a clear message, and a test proves it.

---

## Step 5 — Inspection + damage (3–4 days)

Page: **Inspection** — record an inspection (type: *Discharge* or *Gate-out*) with damage lines.

Business rules:
- A damage line = area code + type code + severity code (format from my Step 1 research).
- Compare discharge vs gate-out inspection: **new damage** = present at gate-out but not at discharge → happened in the terminal.
- An inspection cannot be edited after it is signed off (decide: correction = new inspection?).

**Done when:** the comparison screen shows new damage correctly, with tests for: no damage, same damage both times, new damage, damage that "disappears" (what does that mean? → log the decision).

---

## Step 6 — Storage billing (4–5 days) ⭐ the most important step

Page: **Billing** — storage charge per vehicle and per customer.

Every rule below is a **decision I must make and write down**. My starting proposal:

| Question | Proposal (confirm or change, with reason) |
|---|---|
| Which time zone? | Terminal's local time zone, not UTC, not server time |
| Does gate-in day count? | Yes, it is day 1 |
| Does gate-out day count? | Yes |
| Partial days? | Any part of a calendar day counts as a full day |
| Free days | Set per customer tariff (default 5) |
| Rate | Per day, per customer tariff, in a stated currency |
| Money type | `decimal`, never `double` |
| Rounding | Round once, on the final amount, 2 decimals, `MidpointRounding.AwayFromZero` |
| Vehicle still in yard | Bill "as of" a given date |
| Tariff changes during a stay | Out of scope for now — write it down as a known limit |

Tests (minimum), with 5 free days:
| Gate-in | Gate-out | Days | Chargeable |
|---|---|---|---|
| 1 Jan | 1 Jan | 1 | 0 |
| 1 Jan | 5 Jan | 5 | 0 |
| 1 Jan | 6 Jan | 6 | 1 |
| 28 Feb 2028 | 1 Mar 2028 | 3 (leap year) | 0 |
| 30 Dec | 4 Jan | 6 (year change) | 1 |
| gate-out 23:30 UTC that is next day local | — | counted in local date | — |
| gate-out before gate-in | — | error | — |

**Done when:** all tests pass, I checked 3 invoices by hand on paper and they match.

---

## Step 7 — Dashboard (1–2 days)

Cars in yard, cars by voyage, slots free/used, storage owed per customer.
Write at least one of these queries in **plain SQL first**, then compare with what EF Core generates.

**Done when:** numbers on the dashboard match my own SQL queries.

---

## Step 8 — CI, polish, demo (3–4 days)

- Azure DevOps pipeline: build + run all tests on every pull request; PR cannot merge if red.
- README: what it is, screenshots, how to run, the domain in 5 lines.
- Clean up `DECISIONS.md` and `AGENT-MISTAKES.md` — these are interview material.
- Practise a 5-minute demo: one car, from discharge to invoice.

---

## Claude Code practices to use (and to talk about in the interview)

| Practice | How I use it |
|---|---|
| `CLAUDE.md` | Project rules the agent must follow (see file) |
| Plan mode | Before every step; I review and change the plan before code |
| Test loop | Agent runs `dotnet test` and keeps fixing until green |
| Hook | Run `dotnet build` / tests automatically after edits |
| Subagent | A "reviewer" that checks changes against CLAUDE.md before I open a PR |
| MCP | A SQL Server MCP so the agent can query the real data to check its work |

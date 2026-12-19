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

## A vehicle in the terminal

### Arriving and leaving
- Gate-in: the moment the car enters the terminal. Import: unloaded (discharged) from the ship. Export: arrives by truck or train through the gate.
- Gate-out: the moment the car leaves the terminal. Import: leaves by truck or train. Export: loaded onto the ship.
- "In the terminal" = gated in and not yet gated out.

### Why VIN is not unique forever
- The same car can come back later (returned, re-exported). So the rule is: the same VIN cannot be in the terminal twice AT THE SAME TIME. Old visits stay in the history.

### What we record for each vehicle
- VIN, make, model
- Voyage: which ship trip it came on or leaves on (vessel name + voyage number)
- Customer (consignee): who the car is for. Later this decides the storage price.
- Market: built for North America or not. Decides if the VIN check digit is required.
- Gate-in time, and gate-out time (empty while still in the terminal)

### Open questions
- In real life, is the market known from the manifest, or does someone type it? For now: chosen at check-in.
- Should gate times be stored in UTC or terminal local time? Billing counts local calendar days.
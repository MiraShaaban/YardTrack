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
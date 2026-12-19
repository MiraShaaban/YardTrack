# Agent mistakes I caught

One entry each time the agent's output was wrong, incomplete, or not what I asked.

## YYYY-MM-DD — Step N — short title
- **What I asked:**
- **What it produced:**
- **How I noticed:** (test failed / checked DB / read the code / did it by hand)
- **What I changed:** (code, prompt, CLAUDE.md rule)


## 2026-12-17 — Setup — wrong claim after word swap
- **What I asked:** Replace Azure DevOps with GitHub in PLAN.md, change nothing else.
- **What it produced:** Line 6 said GitHub is part of "Logisoft's stack" — factually wrong.
- **How I noticed:** Read the diff myself; the agent also flagged it but left it because I said "change nothing else".
- **What I changed:** Gave a precise follow-up with the exact wording.
- **Lesson:** A literal find-and-replace can make a true sentence false. Strict scope made the agent report instead of guess — good.

## 2026-12-19 — Step 3b — the agent caught MY mistakes
- **What happened:** My domain notes were committed into DECISIONS.md instead of DOMAIN.md. The agent noticed, used them, and told me instead of moving files outside its scope.
- **Also:** My prompt said "no gate-out logic" but asked for a test that needs gate-out. The agent asked me instead of guessing.
- **How I verified the database rule:** Inside a rolled-back transaction, I inserted the same VIN twice. The database rejected the second in-terminal visit (IX_Vehicles_Vin_InTerminal) but allowed the earlier gated-out visit, and refused to delete a customer with cars (FK).
- **Lesson:** Contradictions and misplaced files in my own instructions are real risks. A precise scope made the agent report them.

## 2026-12-19 — Step 3c — the agent said what it could NOT test
- **What happened:** The agent built the pages but had no browser, so it reported that the check-in form was untested instead of claiming "done".
- **How I closed the gap:** Ran a 10-point browser checklist myself (valid check-in, duplicate, lowercase duplicate, bad VINs, wrong check digit for North America vs Other, empty fields) and checked the stored row in SQL (UTC +00:00).
- **Lesson:** "Build and tests pass" is not "the feature works". The last check is mine.

## Step 4: Yard and gate-out
- The agent's first database test "passed" but proved nothing: there was only one vehicle, so the second vehicle id was NULL. The agent noticed this itself, added a temporary vehicle inside the rolled-back transaction, and ran it again. Lesson: a passing test is not proof until you know it can fail.
- Before applying the migration, the agent pointed out that the move-history query had no index (the filtered indexes only cover current rows) and asked me instead of deciding. I chose to add a plain index; since the migration was not applied yet, it was removed and generated again, not edited by hand.
- The plan said one save per operation, but Move needed two saves in one transaction because of the unique index. The agent said so in its report instead of hiding it.
- Limit of my browser test: the "two users at the same millisecond" case can't be reproduced by hand. My two-tab tests hit the normal checks; the true race is covered by unit tests and the concurrency check.

## Step 5: Inspections and damage
- Encoding bug: build and all 183 tests passed, but the page showed "Â·" and "â€”" instead of "·" and "—". The agent had edited Inspections.razor with a PowerShell command, which saved the file in the wrong encoding. Only my own browser check found it. I told the agent to fix it and to use its Edit tool instead of PowerShell for file edits.
- I reviewed the plan and changed one rule before any code: with no discharge inspection, the agent planned an empty comparison table. I asked for the gate-out lines to be shown as "Cannot tell" so the damage is still visible.
- Good: the agent wrote an extra test proving the correction test can fail (with only the old inspections the answer is different), and checked the database schema itself after applying the migration.
- I pasted my whole prompt by mistake into an answer to the agent's question; the agent noticed it was only a repeat and ignored it. Lesson: check the clipboard before pasting.

## Step 6: Storage billing
- No mistake found. What I checked myself: the SQL before applying, 3 bills on paper against the page, 0 free days and a second currency (by changing a customer in SQL), and the empty / too-early date.
- Good: the agent said clearly what it had NOT tested (it only loaded the page with curl, never changed the date in a browser).
- Good: it spotted an EF Core trap on its own (a default of 5 in the model would turn a real 0 into 5) and marked every hand edit in the migration with a comment.
- Limit: my real data is all from one morning, so the 23:30 UTC and summer-time cases are covered only by unit tests, not by my own check.

## Step 7: Dashboard
- My prompt asked for ToQueryString for every number, but it can't show COUNT queries. The agent asked instead of working around it; we used EF's command log, which shows the exact SQL sent.
- The agent pointed out that "storage owed" would be misleading (gated-out visits, no payments recorded). I changed the label to "Storage charges".
- The About link was in the layout, not the menu, as my prompt said; the agent said so instead of guessing.

## Step 8: CI and README
- My prompt was wrong: I told the agent to change the Azure DevOps line in PLAN.md, but Step 8 already said GitHub Actions. The agent checked the file, made no pointless edit, and told me.
- The agent checked every file and test name in the README actually exists, and ran the test count itself before writing "227".
- It said clearly what it could not verify: the first Linux run happens only on GitHub.
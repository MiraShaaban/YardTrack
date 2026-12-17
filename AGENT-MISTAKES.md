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
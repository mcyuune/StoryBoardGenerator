# Design review: V1 data model and chapter splitting

- **Date:** 2026-12-27
- **Status:** Pending
- **Related:** [V1 PRD](../v1-mvp/PRD.md), #3 (chapters), #36 (Load Project), #33 (REST API), #29 (AI scene segmentation)

## 1. The question

V0 has `Story` → `Scene`. V1 loads a full book or a single chapter and splits it into chapters, then scenes.

- What should the data model look like (`Story` → `Chapter` → `Scene`, or something else)?
- How is a book split into chapters, and how does the user correct a wrong split?
- What does each service take in, return, and do on failure?
- Which REST endpoints does the first V1 step need?

**Constraints:** SQLite + EF Core; one chapter to storyboard first (Step 3), full book later (Step 6); Razor Pages keep working until React.

**Out of scope:** characters (#37), background queue (#34), React.

## 2. Owner proposal

_Written before reading the agent proposals._

## 3. Agent proposal A: simplest design that works

_Paste output here._

## 4. Agent proposal B: designed for the full V1 scope

_Paste output here._

## 5. Critique

_Paste the devil's advocate output here._

## 6. Discussion notes

## 7. Decision

_Summary here; full record in `docs/decisions/`._

---

## Appendix: prompts used

Run each proposal in a **separate** Claude Code session (or as separate teammates) so they don't see each other.

### Proposal A

```text
Read CLAUDE.md, docs/v1-mvp/PRD.md and the current models, services and
Program.cs. Do not write or change any code.

Design question: the V1 data model (V0 has Story -> Scene; V1 adds chapters),
how a book is split into chapters and how the user corrects a wrong split,
service boundaries (input, output, failure for each), and the REST endpoints
needed for the first V1 step: one chapter to storyboard, API only.

Your angle: the SIMPLEST design that works for that first step. Prefer fewer
entities, fewer services and fewer endpoints. Do not design for features that
are out of scope (characters, queue, React).

Answer with:
1. The proposal (entities with key fields, services, endpoints)
2. 2-3 strengths and 2-3 weaknesses
3. What you would change with more time
4. The question you are least sure about
```

### Proposal B

```text
Read CLAUDE.md, docs/v1-mvp/PRD.md and the current models, services and
Program.cs. Do not write or change any code.

Design question: the V1 data model (V0 has Story -> Scene; V1 adds chapters),
how a book is split into chapters and how the user corrects a wrong split,
service boundaries (input, output, failure for each), and the REST endpoints
needed for the first V1 step: one chapter to storyboard, API only.

Your angle: design for the FULL V1 scope (whole books, background generation,
character consistency later), while keeping the first step small. Point out
which parts can be added later without migrations or breaking the API.

Answer with:
1. The proposal (entities with key fields, services, endpoints)
2. 2-3 strengths and 2-3 weaknesses
3. What you would change with more time
4. The question you are least sure about
```

### Critique

```text
You are reviewing three design proposals for the same question. Do not write
code. Play devil's advocate: for EACH proposal, find the strongest objection,
a realistic scenario where it fails, and what it costs to change later.
Then list the 2-3 decisions the owner must make, with the tradeoff for each.
Do not pick a winner.

[paste the question, the owner proposal, proposal A and proposal B]
```

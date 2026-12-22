# Design reviews

How design decisions are made in this project: the owner and AI agents each propose a design independently, a critic challenges all proposals, and the owner decides.

AI agents are used here to widen the options, not to make the decision.

## Process

1. **Frame the question.** Write the problem, constraints and what is out of scope.
2. **Owner proposal first.** The owner writes her own proposal before reading any agent output, so the agents don't set the frame.
3. **Agent proposals.** Two agents propose designs independently, each from a different angle (for example "simplest thing that works" vs "built for the full V1 scope"). No code; each proposal lists tradeoffs and what it would change with more time.
4. **Critique.** A third agent plays devil's advocate against all three proposals, including the owner's.
5. **Decision.** The owner picks a direction (or combines proposals) and records it as a decision record in [`docs/decisions/`](../decisions/), including the options that were rejected and why.

## Reviews

| Date | Topic | Decision |
| --- | --- | --- |
| 2026-12-27 | [V1 part A: one chapter to storyboard](2026-12-27-v1-data-model.md) | Pending |

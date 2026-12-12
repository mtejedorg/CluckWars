---
name: audit-architecture
description: "Cluck Wars architecture audit: the code against its architecture and code rules (patterns, duplication, layering, DI, networking and authority, events, data-driven design), a whole pass or the rule conformance of a branch or diff. Finds problems with proof, verifies them, puts decisions on an interactive page, then drives the fix loop and the re-audit. Use it when he asks whether the code is consistent or follows the rules, for an architecture check before a release, or for `/audit architecture`. Trigger: /audit-architecture"
argument-hint: "[check | full | re-audit] [branch or diff]"
---

# Architecture audit (Cluck Wars)

A Cluck Wars specialization of the shared `audit` skill. Read that skill's `SKILL.md`, sections 2
and 3 (the shared method and rules), then follow `GUIDE.md` in this folder. Run its script from
the repo root. Before a release it runs first: code fixes change what the build does.

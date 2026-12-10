# Architect facts: Cluck Wars

## Orient
- `docs/STATE.md` and recent `git log`. Keep `docs/STATE.md` and `docs/ROADMAP.md` current
  (tick phases, update what is outstanding, add new bugs).

## Specialists
- The routing table has one home: "Agent routing" in the root `CLAUDE.md`. Do not copy it.
- `senior-dev` implements, including the automated tests. `tester` writes test plans and QA
  scenarios, not C#. `qa-reviewer` does the deep pass on large or networking-heavy diffs.
- `mechanics-designer` and `oracle` run on `opus`.

## Rules the review enforces
- `docs/ARCHITECTURE_RULES.md` and `docs/CODE_RULES.md` win over `docs/CONVENTIONS.md`.
- A task spec names the rule IDs (from `librarian`), the interfaces and ScriptableObjects
  involved and the networking implications.

## Wrap-up
- Run `housekeeping` (MemPalace wing `cluckwars`; overrides in the root `CLAUDE.md`,
  "Knowledge routing and housekeeping"). You file the drawers; `librarian` only reads.
- If scripts, folders or assemblies moved, a guard test changed or a new ruling was made,
  have `librarian` update `docs/FILE_STRUCTURE.md` and the rules docs from the commit range.
  You review that diff; you do not edit the rules docs yourself.
- Before a milestone tag, `/code-review ultra` is available.

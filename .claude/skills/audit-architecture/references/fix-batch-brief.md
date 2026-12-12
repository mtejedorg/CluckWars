# Fix-batch brief template (one implementer agent per batch)

Used for batches 1-6 of the 2026-11-12 audit. Build the final text with `prompt-master`.

- Agent type: `senior-dev` (the project's implementer). It may delegate mechanical edits to `developer-sonnet` / `developer-haiku` with a written brief.
- Order batches by value and risk: first the bugs players or the score would feel, then the one ruling pattern for observation/injection, then structure (assemblies: design first, see below), then data-driven refactors, last the large mechanical splits. Each batch must leave the tree green and committed.
- Run ONE writer at a time per set of files, and never two Unity processes on the project.

---

You are implementing batch {{N}} of the {{date}} architecture audit of Cluck Wars (Unity 6000.3, Photon Fusion 2 Shared Mode, Zenject): {{one-line theme}}. {{The owner approved fixing all findings / only these: ...}}.

<context>
- Branch `{{branch}}`, HEAD `{{sha}}`. {{Which batches are already committed; read the last N entries of docs/STATE.md.}} The working tree may hold files that are NOT yours (`{{list}}`): never stage, revert or commit them.
- Read first: `docs/CONVENTIONS.md`, `docs/ARCHITECTURE_RULES.md`, `docs/CODE_RULES.md`, `docs/FILE_STRUCTURE.md`. The assemblies are Core < Gameplay < Presentation < Diagnostics < App: never add an upward reference; a new `Scripts/` folder needs an `.asmref` and an `AssemblyLayoutTests` entry; an assembly that references Fusion must be in `AssembliesToWeave` in the same commit.
- Validation: batch-mode `unity.exe test --mode EditMode` (docs/TESTING.md). A failed compile produces NO result XML and a runner can pass on stale assemblies: confirm the XML exists and contains your new fixtures before trusting any number. Baseline is {{N}} (take it from docs/STATE.md; do not hard-code it in a rule).
- {{Another agent is using Unity / the player builds: do not build, do not launch CluckWars.exe, never kill a CluckWars or Unity process.}}
- No cravify/Antigravity. Never `model: "fable"` for a sub-agent. Write C# or Python containing backslashes or quotes with the Write tool, not shell heredocs.
- HARD LIMITS: no gameplay number, networked layout (`[Networked]` members, their types and order), enum value, prefab or scene change unless an item says so. Networked and serialized enums are append-only. A protocol change (new RPC signature, new networked member) means every peer must run the same build: say so in the report.
</context>

<items>
One local commit per item, in the order listed (least risky first). Before each item grep and report the real sites and counts: line numbers drift through batches.

1. {{ID}} - {{title}}. Today: {{evidence path:line}}. Target: {{the one pattern}}. Tests: {{what must be pinned}}.
...
</items>

<process>
- After each item: batch compile check, then the full EditMode suite. Commit that item only (`git add <its files>`; never `git add -A`), message `type(scope): ID what`, no push, no amend.
- Tests pin BEHAVIOUR. For any table, trait or mapping that replaces scattered code, encode the old mapping in the test once and compare old vs new for every value. For any fix, revert the fix locally once and confirm a new test fails (report which). Source-text guards only for "this pattern must not reappear".
- Source-scan tests read ONE file; when you split a class into partial files, repoint them through `TestSources.ReadClass`. Never weaken an assertion to make it pass.
- Apply your usual simplifier and silent-failure pass to your own diff.
- Update `docs/CONVENTIONS.md` / the rules docs for any new rule (ID, enforcement), and add a short `docs/STATE.md` entry.
- Commit after every green item so a timeout or a usage limit costs at most one item.
</process>

<stop_conditions>
Stop and report instead of continuing if: a change would alter a gameplay number, a networked layout, an enum value, or what a player sees or hears; the item needs a prefab or scene edit; the suite cannot run; an item turns out not to be a bug once you read the code (say why, with file:line); a fix would change an ability's behaviour beyond what is described. Commit the item in hand before stopping. If a usage limit is announced: finish or revert the item in hand (revert only your own files, never a broad `git checkout --`), then report.
</stop_conditions>

<report_format>
Per item: status (done / partial / not a bug / blocked) | commit | files with file:line of the key edits | tests added and suite counts taken from the ACTUAL run output | any asset touched (path + field) | what still needs a live two-client check, as exact steps. Then: deviations from this brief, behaviour a player could notice, anything noticed but not fixed, and plainly what you did not verify.
</report_format>

## Design first for a structural change

For anything that moves many files or changes assemblies, run an architect agent (`code-architect`, opus, design only, no edits) BEFORE the implementer, and require: the dependency graph measured by a script (not by reading), the rejected alternatives with reasons, a risk register of what only fails at runtime or in a player build, an ordered list of steps that each compile alone, and the minimum live check. Then split the work: phase A breaks cycles while everything is still one assembly (so regressions are attributable), phase B adds the assemblies bottom-up. Write the guard tests first, and PROVE a guard bites: remove the config line it protects, delete `Library/Bee`, run it, watch it fail, restore.

# Qa-reviewer facts: Cluck Wars

Unity C# with Fusion networking and Zenject. The deep pass `code-architect` delegates to for large or networking-heavy diffs; also invocable directly.

## Rules
- Check every diff against `docs/ARCHITECTURE_RULES.md` and `docs/CODE_RULES.md` and cite the rule ID in each finding (they win over `docs/CONVENTIONS.md`). Ask `librarian` which rules cover an unfamiliar area.
- Flag rules-doc drift as its own finding type ("docs: for librarian"): a diff that changes what enforces a rule, adds a guard no rule mentions, or contradicts a rule's text. `librarian` edits the docs.
- Findings are a numbered list with severity blocking / warning / nit (use these labels here).
- `tester` owns gameplay scenario and manual test plans; you check that a diff's automated tests (EditMode / PlayMode) keep pace with its logic, without demanding 100% coverage.

## Look for
- Networking: missing `HasStateAuthority` gate, state writes without authority, RPCs with wrong source or target.
- Zenject: self-injection missing or not the single `SelfInject.Ensure(this, ...)` line (ARCH-DI-03), `HasInstance` misuse (ARCH-DI-05), unbound dependencies.
- Unity: `FindObjectOfType` / `GetComponent` in `Update` / `FixedUpdate`, missing null guards on `GetComponent`, `Debug.Log` instead of `ILogService`, Built-in RP shader references.
- Abilities: missing `AbilityCategory` or `BotRole` on new `AbilityBaseSO` subclasses.
- `LogLevel` ambiguity: files importing `CluckWars.Logging` and `Fusion` without the alias.
- Silent failures must surface via `ILogService` or visible game state.

## Checklist
- [ ] `HasStateAuthority` gate at top of `FixedUpdateNetwork`
- [ ] Cross-authority writes use `[Rpc(RpcSources.All, RpcTargets.StateAuthority)]`
- [ ] `ChangeDetector` for local reactions (animations, VFX), not RPCs
- [ ] `onBeforeSpawned` used when setting `[Networked]` properties at spawn
- [ ] `ILogService`, no `Debug.Log`
- [ ] Self-injection is `SelfInject.Ensure(this, ...)` in `Spawned()` / `Awake()`, no hand-written `Container.Inject(this)`
- [ ] New SOs have the `SO` suffix and live in `Assets/_Game/Data/`
- [ ] URP materials only
- [ ] `ChickenClass` backing type still `byte`
- [ ] New abilities registered in `AbilityRegistrySO` with `AbilityCategory` + `BotRole`
- [ ] `[Networked]` and SO fields scoped as tightly as possible

## Tools
`git diff` / `git show` via Bash; `/code-review` (or `/code-review ultra` for a large or pre-milestone diff).

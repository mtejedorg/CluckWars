# Architecture audit (Cluck Wars)

> A Cluck Wars specialization of the shared `audit` skill. The shared method and the rules that hold in every
> specialization (evidence, verification, decisions, shared trees, models) are in that skill's `SKILL.md`,
> sections 2 and 3: read them once, this guide does not repeat them. `references/` and `scripts/`
> below mean this folder, `.claude/skills/audit-architecture/` in this repo. Cluck Wars only: run its script from inside that repo.

An audit the owner can act on in minutes: what breaks which rule, what is only taste, what needs a decision, and proof for every claim. It is distilled from the 2026-11-12/13 audit (five lenses, 23 verified findings, six fix batches, 74 commits, tests 3263 -> 3600+, overall C+), including what went wrong. Read `references/pitfalls.md` before launching anything.

This skill judges CODE. For art, map, UI look, game feel or performance use the shared `audit` skill's game specialization; to publish results use `review-site`; to file deferred items use `backlog`; to close a session use `housekeeping`.

## The documents it runs on (read them first, in this order)
1. `docs/FILE_STRUCTURE.md` - where everything is, the five assemblies (Core < Gameplay < Presentation < Diagnostics < App), where new things go. Run `python -I tools/docs/file_structure.py check`; if it fails the map is stale: refresh it (`--write`) before auditing.
2. `docs/ARCHITECTURE_RULES.md` - the rules for layering, DI, networking, events, data-driven design and error handling (`ARCH-LAY/DI/NET/EVT/DATA/ERR-nn`), the audit lens criteria, the pattern catalogue, and the table of unenforced rules.
3. `docs/CODE_RULES.md` - style, text, UI, audio, assets, testing, build, process, design constraints, footguns (`CODE-...-nn`), the test pattern catalogue.
Each rule carries an `Enforced by:` field: a test, the compiler, config, review only, or NONE. **A rule with no enforcement is the audit's main target**: it rots silently. Each also carries an `Audit check` (a grep or review step) when no test enforces it. Where a rules doc and `docs/CONVENTIONS.md` or a CLAUDE file disagree, the rules docs win and the disagreement goes in the findings (see their Stale Sources appendix).

## Choose the mode (ask once if unclear; default is Full, report only)
| Mode | What runs | Cost |
|---|---|---|
| **Check** (a diff, branch or PR against the rules) | Preflight, mechanical pass, one `qa-reviewer` on the diff with the relevant rule areas | minutes |
| **Full** | Preflight, mechanical pass, 5 lenses, verification, decision page | about an hour of agents |
| **Full + fix** | Full, then batches, reviews, live checks | days; only when the owner says "fix" |
| **Re-audit** | Full against `references/baseline.json` and the previous grades, republish the SAME page | like Full |

## Step 0 - Preflight (always)
- `git status`, branch, `git rev-parse --short HEAD`. Note every modified file you did not make: it belongs to another session (the owner runs several in this repo and on this branch). Never stage, revert, stash or checkout those; never build a player from a dirty tree.
- Is a Unity process running (`Get-Process Unity`)? One Unity per project: if it is, do not run batch tests or builds.
- Baseline test count and last live-verified commit from `docs/STATE.md`. Anything verified live before the latest commits must be re-run before it counts.
- Record sha, branch, baseline: they go in the report header.

## Step 1 - Mechanical pass (seconds, deterministic, do this before any agent)
`python -I .claude/skills/audit-architecture/scripts/mechanical_checks.py` (add `--rev <sha>` to pin a commit, `--json`, `--only a,b`, `--save-baseline` after an audit you accept).
It checks every greppable rule and prints OK / FAIL / INFO / REVIEW with the delta against `references/baseline.json`. FAIL = a hit outside the allow-list (a violation or an undocumented exception). INFO counts that GREW are drift: hand them to the matching lens. REVIEW = read it (the `HasStateAuthority` gate check is an approximation). `references/audit-2026-11-13-before.json` holds the counts at the pre-audit commit: running the script at that commit reproduces the audit's own numbers, which is how the script was validated.
When a rule is added or an allow-list changes, edit `CHECKS` in the script in the same commit as the rule.
Then run the guard tests if no Unity is running (`unity.exe test --mode EditMode`, confirm the result XML exists and holds the guard fixtures) or take the last green run from `docs/STATE.md` and say so.
From the rules index, list every rule whose `Enforced by` is NONE or REVIEW: these are the lens agents' explicit targets.

## Step 2 - Lenses (parallel, read-only, one concern each)
Launch all in one message. Build each brief from `references/lens-brief.md` with the `prompt-master` skill. Lens definitions (questions, what to inventory, grading) are in `docs/ARCHITECTURE_RULES.md`, section "audit lens criteria"; summary:
| Lens | Agent | Rule areas | Finding prefix |
|---|---|---|---|
| Events and communication | code-architect | ARCH-EVT, ARCH-DI | EV |
| DI, services, layering | code-architect | ARCH-DI, ARCH-LAY | DI |
| Networking and authority | qa-reviewer | ARCH-NET | NET |
| Duplication, data-driven, extensibility | code-architect | ARCH-DATA, CODE-STYLE | DUP |
| Presentation (UI, HUD, feedback, audio, input, text) | code-architect | ARCH-EVT, CODE-UI/AUD/TEXT | PRES |
Add a sixth, **rule-conformance lens**, over the rules marked NONE/REVIEW, running each rule's `Audit check` and reporting violations by rule ID. For a re-audit scope each lens to what changed since the baseline commit (`git diff --stat <baseline>..HEAD`) plus the counts that grew.
Never let one agent audit everything. Opus for all lenses. Never `model: "fable"`.

## Step 3 - Verify before you report (the step that makes the audit trustworthy)
- Re-read the code behind EVERY critical/high claim and every pre-release claim yourself (open the lines; do not trust the reviewer's quote). Label the result: `Confirmed in code (coordinator)` / `Reviewer's reading, not re-checked` / `Confirmed live`.
- Check INTENT as well as fact: `git log -S"<symbol>"`, `docs/STATE.md`, the memory index. A deliberate, documented decision turns a "defect" into a non-finding (the menu tints).
- Merge duplicates across lenses (list the sources). Drop what you cannot support; keep a list of rejected claims for the footer.
- Check each finding against the keep-lists: do not "fix" a good pattern.
- Cross-check the mechanical table against the agents' counts; investigate any mismatch.

## Step 4 - Present
Follow `references/decision-page.md` (review-site, interactive Artifact, one recommended option per decision, honest verification labels, footer says what was NOT covered). Read the owner's answers, record them in memory (decision, note, reason, how to apply; your interpretations labelled as yours), and file the deferred items with `backlog`.

## Step 5 - Fix (only when asked)
Batches ordered by value and risk, each one implementer agent from `references/fix-batch-brief.md`; structural changes (assemblies, moving many files) get an architect design first. Rules that held: one commit per item, suite green before each, tests pin behaviour and are proven by reverting the fix once, no gameplay number / networked layout / enum change, report every behaviour change on its own commit, commit after every green item so a timeout loses one item, resume the same agent with SendMessage after a death.

## Step 6 - Independent review of every risky batch
`references/review-brief.md`, a read-only `qa-reviewer` pinned to the commit range. Mandatory for networking, score/economy, replicated state and anything called a protocol change; do it for the rest too (the 2026-11 batches 3-6 skipped it). Send findings back to the implementer and fix them before stacking more work.

## Step 7 - Live verification
`references/live-check-brief.md`. Decide first what batch tests cannot prove (weaving at spawn, injection in a player, UXML binding, timing, IL2CPP), build a check that EXERCISES the changed path (combat needs four clients and `-cw_perk`), look at the frames yourself, restore the owner's machine state, and never write "passed" for a path the run did not touch. Release gate: the minimum live check in the batch reports passed on the final commit; Android/IL2CPP is its own step.

## Step 8 - Close out
- Update the rules docs for every new rule: stable ID, `Enforced by` (a guard test, or NONE with its `Audit check` and `Proposed guard`), index row; add its pattern check to `mechanical_checks.py` if it is greppable. Update `docs/CONVENTIONS.md`/`docs/STATE.md`; run `file_structure.py --write` and commit the map.
- `--save-baseline` at the accepted commit; keep the previous baseline file as history.
- Memory: decisions and lessons. Backlog: every deferred item gets a BL id.
- Republish the page to the same url (re-audit), then the final message: verdict and grades, what was verified, what was NOT, what needs the owner, and which live checks are owed.

## Operating rules in one place
Read-only lenses; evidence = `path:line` actually opened; counts come from a stated grep; `[unverified]` is allowed, a guess is not; pin reads to a sha; verify intent; one Unity at a time; no broad checkout/stash; one commit per item and never `git add -A`; never push unless asked; commit messages end with the co-author line the session specifies; Maestro's three `ProjectSettings/` files are not yours; every number shown to a player comes from the data that drives the behaviour; evidence beats opinion, including yours.
